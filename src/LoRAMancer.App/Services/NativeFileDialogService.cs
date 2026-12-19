using System.Diagnostics;

namespace LoRAMancer.App.Services;

/// <summary>
/// Native file/folder pickers on Linux via zenity (GTK) or kdialog (KDE).
/// Returns null / empty when the user cancels or no dialog tool is installed.
/// </summary>
public sealed class NativeFileDialogService {
    public Task<string?> PickSafeTensorsFileAsync() =>
        PickFileAsync("Select Donor LoRA (.safetensors)", "LoRA / checkpoint", "*.safetensors *.ckpt *.pt");

    public async Task<IReadOnlyList<string>> PickMultipleSafeTensorsFilesAsync() =>
        await PickFilesAsync("Select LoRA Files (.safetensors)", "LoRA", "*.safetensors");

    public Task<string?> PickFolderAsync(string title = "Select Directory") => RunAsync(
        zenity: ["--file-selection", "--directory", $"--title={title}"],
        kdialog: ["--getexistingdirectory", Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "--title", title]);

    public Task<string?> PickScriptFileAsync() =>
        PickFileAsync("Select ComfyUI Startup Script", "Scripts", "*.sh *.py");

    public Task<string?> PickZipFileAsync(string title = "Select Dataset ZIP Archive") =>
        PickFileAsync(title, "ZIP archive", "*.zip");

    public Task<string?> PickFileAsync(string title, string filterName, string patterns) => RunAsync(
        zenity: ["--file-selection", $"--title={title}", $"--file-filter={filterName} | {patterns}", "--file-filter=All files | *"],
        kdialog: ["--getopenfilename", Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), $"{patterns}|{filterName}", "--title", title]);

    private async Task<IReadOnlyList<string>> PickFilesAsync(string title, string filterName, string patterns) {
        string? result = await RunAsync(
            zenity: ["--file-selection", "--multiple", "--separator=\n", $"--title={title}", $"--file-filter={filterName} | {patterns}", "--file-filter=All files | *"],
            kdialog: ["--getopenfilename", Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), $"{patterns}|{filterName}", "--multiple", "--separate-output", "--title", title]);
        return string.IsNullOrWhiteSpace(result)
            ? Array.Empty<string>()
            : result.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    private static async Task<string?> RunAsync(string[] zenity, string[] kdialog) {
        // Prefer the tool matching the desktop, fall back to the other.
        bool kde = string.Equals(Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP"), "KDE", StringComparison.OrdinalIgnoreCase);
        (string, string[])[] order = kde
            ? [("kdialog", kdialog), ("zenity", zenity)]
            : [("zenity", zenity), ("kdialog", kdialog)];

        foreach ((string exe, string[] args) in order) {
            try {
                ProcessStartInfo psi = new(exe) { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true };
                foreach (string a in args) {
                    psi.ArgumentList.Add(a);
                }

                using Process? p = Process.Start(psi);
                if (p is null) {
                    continue;
                }

                string output = (await p.StandardOutput.ReadToEndAsync()).Trim();
                await p.WaitForExitAsync();
                return p.ExitCode == 0 && output.Length > 0 ? output : null;
            } catch (System.ComponentModel.Win32Exception) {
                // not installed, try next
            } catch (Exception ex) {
                Debug.WriteLine($"[NativeFileDialogService] {exe} failed: {ex.Message}");
                return null;
            }
        }

        Debug.WriteLine("[NativeFileDialogService] Neither zenity nor kdialog is installed.");
        return null;
    }
}
