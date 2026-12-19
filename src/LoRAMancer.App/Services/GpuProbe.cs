using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;

namespace LoRAMancer.App.Services;

/// <summary>Linux GPU enumeration: lspci for names, nvidia-smi / amdgpu sysfs for VRAM.</summary>
public static class GpuProbe {
    public sealed record GpuInfo(string Name, double VramGb);

    public static IReadOnlyList<GpuInfo> Enumerate() {
        List<string> names = ListPciDisplayNames();
        Queue<double> nvidiaVram = new(ReadNvidiaVramGb());
        Queue<double> amdVram = new(ReadAmdgpuVramGb());

        List<GpuInfo> result = [];
        foreach (string name in names) {
            double vram = 0;
            if (Regex.IsMatch(name, "NVIDIA", RegexOptions.IgnoreCase) && nvidiaVram.Count > 0) {
                vram = nvidiaVram.Dequeue();
            } else if (Regex.IsMatch(name, @"\bAMD\b|\bATI\b|Radeon", RegexOptions.IgnoreCase) && amdVram.Count > 0) {
                vram = amdVram.Dequeue();
            }

            result.Add(new GpuInfo(name, vram));
        }

        // lspci missing: fall back to nvidia-smi alone.
        if (result.Count == 0) {
            foreach ((string n, double v) in ReadNvidiaNamed()) {
                result.Add(new GpuInfo(n, v));
            }
        }

        return result;
    }

    private static List<string> ListPciDisplayNames() {
        List<string> names = [];
        string? output = Run("lspci", "-mm");
        if (output is null) {
            return names;
        }

        foreach (string line in output.Split('\n')) {
            // slot "class" "vendor" "device" ...
            MatchCollection q = Regex.Matches(line, "\"([^\"]*)\"");
            if (q.Count < 3) {
                continue;
            }

            string cls = q[0].Groups[1].Value;
            if (!cls.Contains("VGA", StringComparison.OrdinalIgnoreCase) &&
                !cls.Contains("3D controller", StringComparison.OrdinalIgnoreCase) &&
                !cls.Contains("Display controller", StringComparison.OrdinalIgnoreCase)) {
                continue;
            }

            names.Add($"{q[1].Groups[1].Value} {q[2].Groups[1].Value}".Trim());
        }

        return names;
    }

    private static List<double> ReadNvidiaVramGb() => ReadNvidiaNamed().Select(x => x.Item2).ToList();

    private static List<(string, double)> ReadNvidiaNamed() {
        List<(string, double)> list = [];
        string? output = Run("nvidia-smi", "--query-gpu=name,memory.total --format=csv,noheader,nounits");
        if (output is null) {
            return list;
        }

        foreach (string line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) {
            string[] parts = line.Split(',', StringSplitOptions.TrimEntries);
            if (parts.Length == 2 && double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double mib)) {
                list.Add(($"NVIDIA {parts[0]}", mib / 1024.0));
            }
        }

        return list;
    }

    private static List<double> ReadAmdgpuVramGb() {
        List<double> list = [];
        try {
            foreach (string card in Directory.GetDirectories("/sys/class/drm", "card*").OrderBy(x => x, StringComparer.Ordinal)) {
                if (!Regex.IsMatch(Path.GetFileName(card), @"^card\d+$")) {
                    continue;
                }

                string vramFile = Path.Combine(card, "device", "mem_info_vram_total");
                if (File.Exists(vramFile) && double.TryParse(File.ReadAllText(vramFile).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double bytes)) {
                    list.Add(bytes / (1024.0 * 1024.0 * 1024.0));
                }
            }
        } catch {
            // sysfs not readable
        }

        return list;
    }

    private static string? Run(string exe, string args) {
        try {
            using Process? p = Process.Start(new ProcessStartInfo(exe, args) {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            });
            if (p is null) {
                return null;
            }

            string output = p.StandardOutput.ReadToEnd();
            if (!p.WaitForExit(5000)) {
                p.Kill();
                return null;
            }

            return p.ExitCode == 0 ? output : null;
        } catch {
            return null;
        }
    }
}
