# CI/CD & Release Pipeline

Two GitHub Actions workflows (Ubuntu runners):

| Workflow | Trigger | What it does |
|---|---|---|
| `ci.yml` | pull requests, manual | shellcheck on `packaging/install.sh`, `loramancer.sh`, `build-installer.sh`; `dotnet build`; unit tests |
| `release.yml` | push to `main`, manual | reads `VERSION`; always runs the tests; if tag `v<VERSION>` does not exist yet, builds the tarball and creates the GitHub release |

## Releasing

1. Change `VERSION` (strict `MAJOR.MINOR.PATCH`).
2. Merge to `main`.
3. The workflow publishes `v<VERSION>` with `loramancer-v<VERSION>-linux-x64.tar.gz`, its `.sha256`, and a standalone `install.sh`.

Pushes to `main` without a version bump only run the tests. The in-app updater and `loramancer-install update` both read these releases, so the asset names must stay `loramancer-vX.Y.Z-linux-x64.tar.gz`.

## Branches

- `main`: Linux, the supported line.
- `windows`: legacy Windows (MAUI) snapshot, unsupported. CI does not run on it.

## Local equivalent

```bash
./loramancer.sh test && ./build-installer.sh targz
```

Tests must pass without a GPU, a display, or network access.
