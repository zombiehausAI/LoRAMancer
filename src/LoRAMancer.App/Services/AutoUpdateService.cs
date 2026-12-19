using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using LoRAMancer.App.Models;

namespace LoRAMancer.App.Services;

public sealed partial class AutoUpdateService {
    private readonly HttpClient _httpClient;
    private const string GitHubApiBase = "https://api.github.com/repos/zombiehausAI/LoRAMancer/releases";
    private const string ReleaseAssetSuffix = "-linux-x64.tar.gz";

    public event Action<int>? OnDownloadProgress;

    public UpdateChannel CurrentChannel { get; set; }

    public AutoUpdateService(HttpClient? httpClient = null) {
        _httpClient = httpClient ?? new HttpClient();
        if (!_httpClient.DefaultRequestHeaders.Contains("User-Agent")) {
            _httpClient.DefaultRequestHeaders.Add("User-Agent", "LoRAMancer-DesktopApp");
        }
        CurrentChannel = DefaultChannel;
    }

    public string CurrentVersion {
        get {
            try {
                // install.sh ships a VERSION file next to the binaries; it is the single source of truth.
                string versionFile = Path.Combine(AppContext.BaseDirectory, "VERSION");
                if (File.Exists(versionFile)) {
                    string v = File.ReadAllText(versionFile).Trim();
                    if (!string.IsNullOrWhiteSpace(v)) {
                        return v;
                    }
                }
            } catch { }

            Assembly assembly = Assembly.GetExecutingAssembly();
            string? infoVer = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            if (!string.IsNullOrWhiteSpace(infoVer)) {
                int plusIndex = infoVer.IndexOf('+');
                return plusIndex >= 0 ? infoVer[..plusIndex] : infoVer;
            }
            Version? version = assembly.GetName().Version;
            return version != null ? $"{version.Major}.{version.Minor}.{version.Build}" : "1.0.0";
        }
    }

    public bool IsDevBuild =>
        CurrentVersion.Contains("-dev", StringComparison.OrdinalIgnoreCase) ||
        CurrentVersion.Contains("-preview", StringComparison.OrdinalIgnoreCase) ||
        CurrentVersion.Contains("-alpha", StringComparison.OrdinalIgnoreCase);

    public UpdateChannel DefaultChannel => IsDevBuild ? UpdateChannel.Dev : UpdateChannel.Stable;

    public async Task<UpdateCheckResult> CheckForUpdatesAsync(UpdateChannel? channel = null, CancellationToken cancellationToken = default) {
        UpdateChannel targetChannel = channel ?? CurrentChannel;
        string endpoint = targetChannel == UpdateChannel.Dev
            ? $"{GitHubApiBase}/tags/dev-preview"
            : $"{GitHubApiBase}/latest";

        try {
            using HttpResponseMessage response = await _httpClient.GetAsync(endpoint, cancellationToken);
            if (response.IsSuccessStatusCode) {
                string json = await response.Content.ReadAsStringAsync(cancellationToken);
                using JsonDocument doc = JsonDocument.Parse(json);
                JsonElement root = doc.RootElement;

                string releaseTitle = root.TryGetProperty("name", out JsonElement nameElem) ? (nameElem.GetString() ?? string.Empty) : string.Empty;
                string tagName = root.TryGetProperty("tag_name", out JsonElement tagElem) ? (tagElem.GetString() ?? string.Empty) : string.Empty;
                string changelog = root.TryGetProperty("body", out JsonElement bodyElem) ? (bodyElem.GetString() ?? string.Empty) : string.Empty;

                string latestVersionStr = ExtractVersionFromRelease(releaseTitle, tagName);
                string downloadUrl = string.Empty;
                string checksumUrl = string.Empty;

                if (root.TryGetProperty("assets", out JsonElement assetsElem) && assetsElem.ValueKind == JsonValueKind.Array) {
                    foreach (JsonElement asset in assetsElem.EnumerateArray()) {
                        string assetName = asset.TryGetProperty("name", out JsonElement aName) ? (aName.GetString() ?? string.Empty) : string.Empty;
                        string assetDownload = asset.TryGetProperty("browser_download_url", out JsonElement aUrl) ? (aUrl.GetString() ?? string.Empty) : string.Empty;

                        if (assetName.EndsWith(ReleaseAssetSuffix, StringComparison.OrdinalIgnoreCase)) {
                            if (string.IsNullOrEmpty(downloadUrl) || assetName.Contains(latestVersionStr, StringComparison.OrdinalIgnoreCase)) {
                                downloadUrl = assetDownload;
                            }
                        } else if (assetName.EndsWith(".sha256", StringComparison.OrdinalIgnoreCase)) {
                            checksumUrl = assetDownload;
                        }
                    }
                }

                string sha256 = string.Empty;
                if (!string.IsNullOrWhiteSpace(checksumUrl)) {
                    try {
                        string checksumContent = await _httpClient.GetStringAsync(checksumUrl, cancellationToken);
                        string assetName = !string.IsNullOrWhiteSpace(downloadUrl) ? Path.GetFileName(new Uri(downloadUrl).AbsolutePath) : string.Empty;
                        sha256 = ParseSha256Checksum(checksumContent, assetName);
                    } catch { }
                }

                bool isNewer = CompareVersions(latestVersionStr, CurrentVersion) > 0;

                return new UpdateCheckResult {
                    IsUpdateAvailable = isNewer,
                    CurrentVersion = CurrentVersion,
                    LatestVersion = latestVersionStr,
                    DownloadUrl = downloadUrl,
                    Sha256Checksum = sha256,
                    Changelog = changelog,
                    IsMandatory = false
                };
            }
        } catch { }

        // API rate-limited or unreachable: report no update.
        return DefaultResult();
    }

    private UpdateCheckResult DefaultResult() {
        return new UpdateCheckResult {
            IsUpdateAvailable = false,
            CurrentVersion = CurrentVersion,
            LatestVersion = CurrentVersion
        };
    }

    public async Task<string> DownloadUpdateAsync(string downloadUrl, string expectedSha256, CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrWhiteSpace(downloadUrl);

        string tempFile = Path.Combine(Path.GetTempPath(), $"loramancer-update-{Guid.NewGuid():N}.tar.gz");

        using HttpResponseMessage response = await _httpClient.GetAsync(downloadUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        long? totalBytes = response.Content.Headers.ContentLength;
        await using Stream contentStream = await response.Content.ReadAsStreamAsync(cancellationToken);

        using IncrementalHash? incrementalSha = !string.IsNullOrWhiteSpace(expectedSha256)
            ? IncrementalHash.CreateHash(HashAlgorithmName.SHA256)
            : null;

        await using (FileStream fileStream = new(tempFile, FileMode.Create, FileAccess.Write, FileShare.None, 65536, useAsync: true)) {
            byte[] buffer = new byte[65536];
            long totalRead = 0;
            int bytesRead;

            while ((bytesRead = await contentStream.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken)) != 0) {
                await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
                incrementalSha?.AppendData(buffer.AsSpan(0, bytesRead));
                totalRead += bytesRead;

                if (totalBytes.HasValue && totalBytes.Value > 0) {
                    int progress = (int)((double)totalRead / totalBytes.Value * 100);
                    OnDownloadProgress?.Invoke(progress);
                }
            }

            await fileStream.FlushAsync(cancellationToken);
        }

        if (incrementalSha != null && !string.IsNullOrWhiteSpace(expectedSha256)) {
            byte[] hash = incrementalSha.GetHashAndReset();
            string calculatedHash = Convert.ToHexString(hash);
            if (!string.Equals(calculatedHash, expectedSha256, StringComparison.OrdinalIgnoreCase)) {
                try {
                    File.Delete(tempFile);
                } catch { }
                throw new InvalidOperationException($"Downloaded update failed SHA256 checksum verification. (Expected: {expectedSha256}, Got: {calculatedHash})");
            }
        }

        return tempFile;
    }

    /// <summary>
    /// Extracts the downloaded release tarball and runs its own install.sh (user-level, ~/.local), then starts the new version.
    /// Runs detached so the installer survives this process exiting.
    /// </summary>
    public void LaunchInstallerAndExit(string tarballPath) {
        ArgumentException.ThrowIfNullOrWhiteSpace(tarballPath);
        if (!File.Exists(tarballPath)) {
            throw new FileNotFoundException("Update archive not found", tarballPath);
        }

        string workDir = Path.Combine(Path.GetTempPath(), $"loramancer-update-{Guid.NewGuid():N}");
        Directory.CreateDirectory(workDir);

        string script =
            $"set -e; tar -xzf '{tarballPath}' -C '{workDir}' --strip-components=1; " +
            $"LORAMANCER_UPDATE=1 bash '{workDir}/install.sh' install; " +
            $"rm -rf '{workDir}' '{tarballPath}'; " +
            $"exec \"$HOME/.local/bin/loramancer\"";

        ProcessStartInfo psi = new("setsid") { UseShellExecute = false, CreateNoWindow = true };
        psi.ArgumentList.Add("bash");
        psi.ArgumentList.Add("-c");
        psi.ArgumentList.Add($"sleep 1; {script}");
        Process.Start(psi);

        Environment.Exit(0);
    }

    private static string ExtractVersionFromRelease(string title, string tag) {
        Match match = DevVersionRegex().Match(title);
        if (match.Success) {
            return match.Groups[1].Value;
        }

        Match vMatch = TitleVersionRegex().Match(title);
        if (vMatch.Success) {
            return vMatch.Groups[1].Value;
        }

        return tag.TrimStart('v', 'V');
    }

    private static string ParseSha256Checksum(string content, string targetAssetName = "") {
        if (string.IsNullOrWhiteSpace(content)) {
            return string.Empty;
        }

        string[] lines = content.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (!string.IsNullOrWhiteSpace(targetAssetName)) {
            foreach (string line in lines) {
                if (line.Contains(targetAssetName, StringComparison.OrdinalIgnoreCase)) {
                    string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length > 0 && parts[0].Length == 64) {
                        return parts[0];
                    }
                }
            }
        }

        foreach (string line in lines) {
            if (line.EndsWith(ReleaseAssetSuffix, StringComparison.OrdinalIgnoreCase)) {
                string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length > 0 && parts[0].Length == 64) {
                    return parts[0];
                }
            }
        }

        if (lines.Length > 0) {
            string[] parts = lines[0].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 1 && parts[0].Length == 64) {
                return parts[0];
            }
            if (parts.Length > 1 && parts[0].Length == 64 && (string.IsNullOrWhiteSpace(targetAssetName) || parts[1].Equals(targetAssetName, StringComparison.OrdinalIgnoreCase))) {
                return parts[0];
            }
        }

        return string.Empty;
    }

    public static int CompareVersions(string v1, string v2) {
        if (string.Equals(v1, v2, StringComparison.OrdinalIgnoreCase)) {
            return 0;
        }

        string base1 = SplitVersion(v1, out string suffix1);
        string base2 = SplitVersion(v2, out string suffix2);

        if (Version.TryParse(base1, out Version? ver1) && Version.TryParse(base2, out Version? ver2)) {
            int baseComparison = ver1.CompareTo(ver2);
            if (baseComparison != 0) {
                return baseComparison;
            }
        }

        if (suffix1.StartsWith("dev.", StringComparison.OrdinalIgnoreCase) &&
            suffix2.StartsWith("dev.", StringComparison.OrdinalIgnoreCase)) {
            if (int.TryParse(suffix1[4..], out int run1) && int.TryParse(suffix2[4..], out int run2)) {
                return run1.CompareTo(run2);
            }
        }

        if (string.IsNullOrEmpty(suffix1) && !string.IsNullOrEmpty(suffix2)) {
            return 1;
        }
        if (!string.IsNullOrEmpty(suffix1) && string.IsNullOrEmpty(suffix2)) {
            return -1;
        }

        return string.Compare(v1, v2, StringComparison.OrdinalIgnoreCase);
    }

    private static string SplitVersion(string fullVersion, out string suffix) {
        int dashIdx = fullVersion.IndexOf('-');
        if (dashIdx >= 0) {
            suffix = fullVersion[(dashIdx + 1)..];
            return fullVersion[..dashIdx];
        }
        suffix = string.Empty;
        return fullVersion;
    }

    [GeneratedRegex(@"\(([^)]+)\)")]
    private static partial Regex DevVersionRegex();

    [GeneratedRegex(@"v?(\d+\.\d+\.\d+)")]
    private static partial Regex TitleVersionRegex();
}
