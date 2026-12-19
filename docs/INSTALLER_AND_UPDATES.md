# Installation, Packaging & Updates (Linux)

LoRAMancer installs entirely into your home directory. Root is never needed (only your distribution's package manager for system libraries such as WebKitGTK).

## Install

Download `install.sh` and the release tarball from the [latest release](https://github.com/zombiehausAI/LoRAMancer/releases/latest), or run the installer directly, which downloads and verifies (SHA-256) the newest release:

```bash
curl -fsSL https://github.com/zombiehausAI/LoRAMancer/releases/latest/download/install.sh | bash -s -- install
```

From an extracted tarball: `./install.sh install`. From a source checkout: `./loramancer.sh install` (publishes, then installs).

## Where files go

| What | Path | Override |
|---|---|---|
| Application (replaced on every update) | `~/.local/opt/loramancer` | `LORAMANCER_HOME` |
| Launchers (`loramancer`, `loramancer-install`) | `~/.local/bin` | `LORAMANCER_PREFIX` |
| Desktop entry and icons | `~/.local/share/applications`, `~/.local/share/icons` | `LORAMANCER_PREFIX` |
| Your data: settings, database, themes, `.venv`, `tools/ai-toolkit`, caches, outputs | `~/.loramancer` | `LORAMANCER_DATA` |

Updates only replace the application folder. The training environment and your library in `~/.loramancer` are never touched.

## Commands

```bash
loramancer-install status          # version, paths, GPU + PyTorch wheel index, missing dependencies
loramancer-install update --check  # exit code 10 when a newer release exists
loramancer-install update          # install the newest release
loramancer-install uninstall       # remove the app, keep ~/.loramancer
loramancer-install uninstall --purge   # also delete ~/.loramancer (or PURGE=1)
loramancer-install deps            # only check system dependencies
```

The app also checks GitHub releases (Settings / Updates) and can update itself: it downloads `loramancer-vX.Y.Z-linux-x64.tar.gz`, verifies the checksum, runs that release's own `install.sh`, and restarts.

## System dependencies

| Needed | For | openSUSE / Debian / Fedora / Arch package |
|---|---|---|
| **git** | cloning ai-toolkit | `git` |
| **Python 3.12** (3.11+ works) | training environment | `python312` / `python3 python3-venv` / `python3` / `python` |
| **WebKitGTK 4.1** | the window | `libwebkit2gtk-4_1-0` / `libwebkit2gtk-4.1-0` / `webkit2gtk4.1` / `webkit2gtk-4.1` |
| pciutils (`lspci`) | GPU detection | `pciutils` |
| zenity or kdialog | file dialogs | `zenity` |
| wl-clipboard or xclip | copy buttons | `wl-clipboard` / `xclip` |
| ffmpeg | video thumbnails | `ffmpeg` |
| libnotify | notifications | `libnotify` / `libnotify-bin` |

`./loramancer.sh doctor` lists what is missing and prints the install command for your distribution.

## Building a release

```bash
./loramancer.sh build      # dotnet build
./loramancer.sh test       # unit tests
./build-installer.sh targz # test + publish self-contained linux-x64 + dist/loramancer-vX.Y.Z-linux-x64.tar.gz (+ .sha256, install.sh)
```

`VERSION` is the single source of truth. Pushing a bumped `VERSION` to `main` makes the release workflow publish `v<VERSION>`. See [CI/CD](CI_CD.md).
