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

    public static string RocmDirectory => Environment.GetEnvironmentVariable("ROCM_PATH") is { Length: > 0 } p ? p : "/opt/rocm";
}
