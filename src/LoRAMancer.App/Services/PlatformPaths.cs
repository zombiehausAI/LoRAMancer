namespace LoRAMancer.App.Services;

/// <summary>Linux locations for the Python venv and related tooling.</summary>
public static class PlatformPaths {
    public const string DefaultPython = "python3";

    /// <summary>Interpreter inside a venv (venv/bin/python).</summary>
    public static string VenvPython(string venvPath) => Path.Combine(venvPath, "bin", "python");

    /// <summary>Maps a legacy Windows setting value ("python.exe") to the Linux interpreter name.</summary>
    public static string NormalizePython(string? configured) =>
        string.IsNullOrWhiteSpace(configured) || configured.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? DefaultPython
            : configured;

    /// <summary>Prefers python3.12 (what ai-toolkit and the PyTorch wheels target), then 3.11, then python3.</summary>
    public static string FindPython() =>
        new[] { "python3.12", "python3.11" }.FirstOrDefault(c => OnPath(c) != null) ?? DefaultPython;

    public static string? OnPath(string executable) {
        foreach (string dir in (Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)) {
            string candidate = Path.Combine(dir, executable);
            if (File.Exists(candidate)) {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>
    /// Mutable per-user data (settings, .venv, tools/ai-toolkit, cache, outputs). Kept out of the install directory so
    /// updates, which replace the install directory, never touch it. Override with LORAMANCER_DATA.
    /// </summary>
    public static string DataRoot {
        get {
            string? custom = Environment.GetEnvironmentVariable("LORAMANCER_DATA");
            string root = !string.IsNullOrWhiteSpace(custom)
                ? custom
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".loramancer");
            Directory.CreateDirectory(root);
            return root;
        }
    }

    public static string RocmDirectory => Environment.GetEnvironmentVariable("ROCM_PATH") is { Length: > 0 } p ? p : "/opt/rocm";
}
