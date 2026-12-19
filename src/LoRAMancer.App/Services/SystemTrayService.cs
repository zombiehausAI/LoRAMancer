using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Photino.Blazor;

namespace LoRAMancer.App.Services;

/// <summary>
/// Desktop integration for the main window: raise/restore, desktop notifications (notify-send) and clean exit.
/// There is no tray icon on Linux (no portable tray API), so "minimize to tray" is not offered.
/// </summary>
public sealed class SystemTrayService : IDisposable {
    private readonly ILogger<SystemTrayService> _logger;
    private PhotinoBlazorApp? _app;
    private bool _isExiting;

    public SystemTrayService(ILogger<SystemTrayService> logger) {
        _logger = logger;
    }

    public void Initialize(PhotinoBlazorApp app) {
        _app = app;
    }

    public void RestoreWindow() {
        try {
            _app?.MainWindow.SetMinimized(false);
            _app?.MainWindow.SetTopMost(true);
            _app?.MainWindow.SetTopMost(false);
        } catch (Exception ex) {
            _logger.LogWarning(ex, "SystemTrayService: failed to restore window.");
        }
    }

    public void ShowBalloonNotification(string title, string message) {
        try {
            ProcessStartInfo psi = new("notify-send") { UseShellExecute = false, CreateNoWindow = true };
            psi.ArgumentList.Add("--app-name=LoRAMancer");
            psi.ArgumentList.Add(title);
            psi.ArgumentList.Add(message);
            Process.Start(psi)?.Dispose();
        } catch (Exception ex) {
            // notify-send not installed or no notification daemon: notifications are best-effort.
            _logger.LogDebug(ex, "SystemTrayService: notification skipped.");
        }
    }

    public void ExitApplication() {
        if (_isExiting) {
            return;
        }

        _isExiting = true;
        _logger.LogInformation("SystemTrayService: exiting application.");
        try {
            _app?.MainWindow.Close();
        } catch {
            // fall through to hard exit
        }

        Task.Delay(600).ContinueWith(_ => Environment.Exit(0));
    }

    public void Dispose() { }
}
