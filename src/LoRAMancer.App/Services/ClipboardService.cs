using System.Diagnostics;

namespace LoRAMancer.App.Services;

/// <summary>Copies text to the system clipboard on Linux (Wayland via wl-copy, X11 via xclip/xsel).</summary>
public sealed class ClipboardService {
    public async Task<bool> SetTextAsync(string text) {
        (string, string)[] candidates = [
            ("wl-copy", ""),
            ("xclip", "-selection clipboard"),
            ("xsel", "--clipboard --input")
        ];

        foreach ((string exe, string args) in candidates) {
            try {
                using Process? p = Process.Start(new ProcessStartInfo(exe, args) {
                    RedirectStandardInput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
                if (p is null) {
                    continue;
                }

                await p.StandardInput.WriteAsync(text);
                p.StandardInput.Close();
                // wl-copy/xclip may stay alive to serve the selection; do not wait for exit.
                return true;
            } catch (System.ComponentModel.Win32Exception) {
                // tool not installed, try next
            }
        }

        System.Diagnostics.Debug.WriteLine("No clipboard tool found. Install wl-clipboard (Wayland) or xclip/xsel (X11).");
        return false;
    }
}
