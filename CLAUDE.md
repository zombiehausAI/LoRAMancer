# CLAUDE.md

Guidance for Claude Code (claude.ai/code) in this repository.

## Overview

LoRAMancer is a Linux LoRA manager and training orchestrator: .NET 10, Blazor hosted in a native window by Photino.Blazor (WebKitGTK), MudBlazor UI, ai-toolkit as the training engine (cloned and run from a per-user Python venv).

- `src/LoRAMancer.App`: the whole app (`Program.cs` is the entry point and DI root; `Services/`, `Engines/`, `Components/`, `Models/`, `wwwroot/`). Assembly name is `loramancer`.
- `src/LoRAMancer.PluginSdk`: plugin contract. `plugins/*` are C# and Python plugins, bundled into the release.
- `tests/LoRAMancer.Tests`: xUnit. It compiles selected source files from the app (see the `Compile Include` list in its csproj), so a new service that tests need must be added there. Tests must pass without a GPU, display or network.

## Branches

- `main`: Linux, the supported line.
- `windows`: frozen legacy Windows (MAUI) snapshot, tag `windows-last-tested`. Unsupported; do not merge into it from `main`.

## Commands

Use `./loramancer.sh`: `build`, `test`, `run`, `publish`, `install`, `uninstall`, `doctor`. `./build-installer.sh targz` tests, publishes self-contained linux-x64 and packages `dist/loramancer-vX.Y.Z-linux-x64.tar.gz` (+ `.sha256`, standalone `install.sh`).

Single test: `dotnet test tests/LoRAMancer.Tests --filter "FullyQualifiedName~AmdVenvProvisionerTests"`

CI: `.github/workflows/ci.yml` (PRs: shellcheck, build, test) and `release.yml` (push to `main`: publishes release `v$(cat VERSION)` only if that tag does not exist; bump `VERSION` to release). `VERSION` is the single source of truth and is stamped into the assembly and shipped next to the binary.

## Project rules (shared with gasp and AppSetupScripts)

- **User-level install only, never root.** App in `~/.local/opt/loramancer`, launchers in `~/.local/bin`, desktop entry/icons in `~/.local/share`. `packaging/install.sh` provides `install`, `update`, `status`, `uninstall [--purge]`, `deps`; it is shipped inside the tarball and the in-app updater (`AutoUpdateService`) runs the new release's `install.sh`. Keep the release asset name `loramancer-vX.Y.Z-linux-x64.tar.gz`.
- **No hardcoded personal paths.** Everything is overridable by environment: `LORAMANCER_PREFIX`, `LORAMANCER_HOME`, `LORAMANCER_DATA`, `LORAMANCER_REPO`, `LORAMANCER_GPU_VENDOR`. Environment wins.
- **The install directory is replaced on every update.** All mutable data (settings, database, themes, `.venv`, `tools/ai-toolkit`, caches, outputs) goes under `PlatformPaths.DataRoot` (`~/.loramancer`). Never write to `AppContext.BaseDirectory`, and never spell the data directory as a literal (Linux is case-sensitive; `.LoRAMancer` and `.loramancer` are different folders).
- **Safe shell.** `set -euo pipefail`; guard every `rm -rf` on a variable with `"${VAR:?}"`; verify downloads with SHA-256; never auto-accept licenses; bind servers to `127.0.0.1` unless asked.
- Shell scripts must pass `shellcheck -S warning` (CI runs it).

## Architecture notes

- **GPU detection** (`AmdVenvProvisioner`, `GpuProbe`): `lspci` for adapters, `nvidia-smi` / amdgpu sysfs for VRAM, most VRAM wins, virtual and integrated Intel adapters are ignored. `GetTorchPlan(vendor)` maps the vendor to the official PyTorch index (`rocm7.2`, `cu128`, `xpu`, `cpu`), configurable per vendor in `AppSettings`; `InstallTorchAsync` is the single place that runs `pip install torch ...`. Do not match vendor names with substring regexes that can hit "Corporation" (`ati`); use word boundaries.
- **Platform helpers**: `PlatformPaths` (venv python, data root, ROCm dir), `DesktopShell` (`xdg-open`, reveal via FileManager1, firewall port via pkexec), `NativeFileDialogService` (zenity/kdialog), `ClipboardService` (wl-copy/xclip/xsel), `SystemTrayService` (notify-send and exit only; Linux has no portable tray), `ImageThumbnailer` (SkiaSharp with EXIF orientation; do not use SixLabors.ImageSharp 3.2+, which fails Release builds without a commercial license key). New code must use these instead of calling `Process.Start`, `explorer.exe` or `UseShellExecute = true` directly (it does nothing useful on Linux).
- **Training**: `TrainingRunnerService` runs ai-toolkit's `run.py` with the venv python and per-vendor environment variables (ROCm: `HSA_OVERRIDE_GFX_VERSION` etc., overridable from the environment). `AmdVenvProvisioner.PatchAiToolkitSources` applies small source fixes to the ai-toolkit checkout.
- **Remote/web**: `NetworkServerService` is an embedded Kestrel server serving the same app to browsers (PWA) plus a REST/SSE API; `PublicTunnelService` wraps cloudflared.
- Plugins are discovered from `plugins/` next to the binary (bundled) and run Python in `~/.loramancer/scraper_venv` or their own venv.
