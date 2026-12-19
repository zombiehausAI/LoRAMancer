using System.Diagnostics;

namespace LoRAMancer.App.Services;

/// <summary>Linux desktop integration: open files/folders/URLs with the default app, reveal a file in the file manager, open firewall ports.</summary>
public static class DesktopShell {
    /// <summary>Opens a file, folder or URL with the user's default application (xdg-open).</summary>
    public static void Open(string pathOrUrl) {
        ArgumentException.ThrowIfNullOrWhiteSpace(pathOrUrl);
        Spawn("xdg-open", pathOrUrl);
    }

    /// <summary>Shows a file selected in the file manager (org.freedesktop.FileManager1), falling back to opening its folder.</summary>
    public static void Reveal(string filePath) {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        string full = Path.GetFullPath(filePath);
        string uri = new Uri(full).AbsoluteUri;

        if (PlatformPaths.OnPath("dbus-send") != null) {
            try {
                using Process? p = Process.Start(new ProcessStartInfo("dbus-send") {
                    ArgumentList = {
                        "--session", "--print-reply", "--dest=org.freedesktop.FileManager1",
                        "/org/freedesktop/FileManager1", "org.freedesktop.FileManager1.ShowItems",
                        $"array:string:{uri}", "string:"
                    },
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
                if (p != null && p.WaitForExit(3000) && p.ExitCode == 0) {
                    return;
                }
            } catch {
                // no file manager on the bus: fall through
            }
        }

        Open(Directory.Exists(full) ? full : Path.GetDirectoryName(full) ?? full);
    }

    /// <summary>
    /// Allows a TCP port through the local firewall (firewalld or ufw) using pkexec for the graphical admin prompt.
    /// Returns a short human-readable result.
    /// </summary>
    public static async Task<(bool Success, string Message)> AllowTcpPortAsync(int port) {
        (string exe, string[] args)? command =
            PlatformPaths.OnPath("firewall-cmd") != null ? ("firewall-cmd", [$"--add-port={port}/tcp", "--permanent"]) :
            PlatformPaths.OnPath("ufw") != null ? ("ufw", ["allow", $"{port}/tcp"]) :
            null;

        if (command is null) {
            return (false, "No firewalld or ufw found; no firewall rule needed or open the port manually.");
        }

        string runner = PlatformPaths.OnPath("pkexec") != null ? "pkexec" : "sudo";
        ProcessStartInfo psi = new(runner) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true };
        psi.ArgumentList.Add(command.Value.exe);
        foreach (string a in command.Value.args) {
            psi.ArgumentList.Add(a);
        }

        using Process? process = Process.Start(psi);
        if (process is null) {
            return (false, "Could not start the firewall command.");
        }

        await process.WaitForExitAsync();
        if (process.ExitCode == 126 || process.ExitCode == 127 && runner == "pkexec") {
            return (false, "Administrator authorization was cancelled.");
        }
        if (process.ExitCode != 0) {
            return (false, $"{command.Value.exe} failed (code {process.ExitCode}).");
        }

        if (command.Value.exe == "firewall-cmd") {
            ProcessStartInfo reload = new(runner) { UseShellExecute = false, CreateNoWindow = true };
            reload.ArgumentList.Add("firewall-cmd");
            reload.ArgumentList.Add("--reload");
            using Process? r = Process.Start(reload);
            if (r != null) {
                await r.WaitForExitAsync();
            }
        }

        return (true, $"Port {port}/tcp allowed ({command.Value.exe}).");
    }

    private static void Spawn(string exe, string argument) {
        ProcessStartInfo psi = new(exe) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, RedirectStandardOutput = true };
        psi.ArgumentList.Add(argument);
        Process.Start(psi)?.Dispose();
    }
}
