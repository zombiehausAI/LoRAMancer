#!/usr/bin/env bash
# LoRAMancer installer / updater. Everything lives in your home directory; root is never needed.
#
#   install.sh install [--version X.Y.Z]   install (from this tarball, or download the latest release)
#   install.sh update  [--check]           install the newest GitHub release (--check only reports)
#   install.sh status                      show what is installed, the GPU / PyTorch wheel index, and dependencies
#   install.sh uninstall [--purge]         remove LoRAMancer (--purge, or PURGE=1, also deletes ~/.loramancer user data)
#   install.sh deps                        only check system dependencies
#
# Options (environment variables):
#   LORAMANCER_PREFIX   base folder for launchers, icons and desktop entries   (~/.local)
#   LORAMANCER_HOME     where the application is installed                     (~/.local/opt/loramancer)
#   LORAMANCER_DATA     settings, .venv, ai-toolkit, caches, outputs           (~/.loramancer)
#   LORAMANCER_REPO     GitHub repository to download releases from            (zombiehausAI/LoRAMancer)
#   PURGE=1             same as uninstall --purge
set -euo pipefail

REPO="${LORAMANCER_REPO:-zombiehausAI/LoRAMancer}"
PLATFORM="linux-x64"

PREFIX="${LORAMANCER_PREFIX:-${HOME}/.local}"
OPT_DIR="${LORAMANCER_HOME:-${PREFIX}/opt/loramancer}"
BIN_DIR="${PREFIX}/bin"
APP_DIR="${PREFIX}/share/applications"
ICON_SVG_DIR="${PREFIX}/share/icons/hicolor/scalable/apps"
ICON_PNG_DIR="${PREFIX}/share/icons/hicolor/512x512/apps"
DATA_DIR="${LORAMANCER_DATA:-${HOME}/.loramancer}"

SCRIPT_DIR="$(cd "$(dirname "$(readlink -f "${BASH_SOURCE[0]}")")" && pwd)"
WORK_DIR=""

if [[ -t 1 && -z "${NO_COLOR:-}" ]]; then
    RED=$'\e[31m'; GREEN=$'\e[32m'; YELLOW=$'\e[33m'; BOLD=$'\e[1m'; RESET=$'\e[0m'
else
    RED=""; GREEN=""; YELLOW=""; BOLD=""; RESET=""
fi
info() { echo "${BOLD}==>${RESET} $*"; }
ok()   { echo "${GREEN}[ok]${RESET} $*"; }
warn() { echo "${YELLOW}[warn]${RESET} $*" >&2; }
die()  { echo "${RED}[error]${RESET} $*" >&2; exit 1; }

# Must not end in a failing test: under set -e that would turn a successful run into exit status 1.
cleanup() {
    if [[ -n "${WORK_DIR}" ]]; then
        rm -rf "${WORK_DIR:?}"
    fi
    return 0
}
trap cleanup EXIT

usage() { sed -n '2,17p' "${BASH_SOURCE[0]}" | sed 's/^# \{0,1\}//'; }

# ---------------------------------------------------------------- helpers

installed_version() {
    [[ -f "${OPT_DIR}/VERSION" ]] && tr -d '[:space:]' < "${OPT_DIR}/VERSION" || true
}

have() { command -v "$1" >/dev/null 2>&1; }

have_webkit() {
    local f
    for f in /usr/lib*/libwebkit2gtk-4.1.so* /usr/lib/*/libwebkit2gtk-4.1.so* /usr/local/lib*/libwebkit2gtk-4.1.so*; do
        [[ -e "${f}" ]] && return 0
    done
    return 1
}

# true when $1 is strictly newer than $2
version_gt() {
    [[ "$1" != "$2" && "$(printf '%s\n%s\n' "$1" "$2" | sort -V | tail -n1)" == "$1" ]]
}

check_arch() {
    case "$(uname -m)" in
        x86_64|amd64) ;;
        *) die "Unsupported architecture $(uname -m); releases are built for ${PLATFORM} only." ;;
    esac
}

pkg_hint() {
    local id="" like=""
    if [[ -r /etc/os-release ]]; then
        # shellcheck disable=SC1091
        id="$(. /etc/os-release; echo "${ID:-}")"; like="$(. /etc/os-release; echo "${ID_LIKE:-}")"
    fi
    case " ${id} ${like} " in
        *" opensuse"*|*" suse"*) echo "sudo zypper install -y git python312 pciutils zenity libwebkit2gtk-4_1-0" ;;
        *" debian"*|*" ubuntu"*) echo "sudo apt-get install -y git python3 python3-venv pciutils zenity libwebkit2gtk-4.1-0" ;;
        *" fedora"*|*" rhel"*)   echo "sudo dnf install -y git python3 pciutils zenity webkit2gtk4.1" ;;
        *" arch"*)               echo "sudo pacman -S --needed git python pciutils zenity webkit2gtk-4.1" ;;
        *)                       echo "install git, python 3.12, pciutils, zenity (or kdialog) and WebKitGTK 4.1 with your package manager" ;;
    esac
}

# Prints the detected GPU and the official PyTorch wheel index the app will use (same rules as the app itself).
# Returns 1 when the GPU needs a driver stack that is missing.
gpu_report() {
    local line vendor="" index="" rc=0
    line="$(lspci 2>/dev/null | grep -iE 'vga|3d controller|display controller' | head -n1 || true)"
    if [[ -z "${line}" ]]; then
        echo "GPU:         none detected (lspci missing or no GPU) -> CPU wheels"
        return 0
    fi
    if grep -qi 'nvidia' <<<"${line}"; then
        vendor="NVIDIA"; index="https://download.pytorch.org/whl/cu128"
        have nvidia-smi || { warn "NVIDIA GPU found but nvidia-smi is missing: install the NVIDIA driver."; rc=1; }
    elif grep -qiE 'advanced micro|\bAMD\b|radeon' <<<"${line}"; then
        vendor="AMD"; index="https://download.pytorch.org/whl/rocm7.2"
        if ! have rocminfo; then
            warn "AMD GPU found but rocminfo is missing: install the ROCm driver stack (https://rocm.docs.amd.com)."
            rc=1
        fi
        id -nG | grep -qE '\b(render|video)\b' || warn "User '${USER:-$(id -un)}' is not in the 'render' or 'video' group, which GPU access usually needs."
    elif grep -qi 'intel' <<<"${line}" && grep -qiE 'arc|data center|flex' <<<"${line}"; then
        vendor="Intel Arc"; index="https://download.pytorch.org/whl/xpu"
    else
        vendor="unsupported or integrated"; index="https://download.pytorch.org/whl/cpu"
    fi
    echo "GPU:         ${vendor} (${line#*: })"
    echo "PyTorch:     ${index}"
    return "${rc}"
}

# Reports missing system dependencies. Never blocks the install; returns 1 if a required one is missing.
check_deps() {
    local missing_req=() missing_opt=()
    have git || missing_req+=("git (ai-toolkit is cloned during setup)")
    have python3.12 || have python3.11 || have python3 || missing_req+=("python 3.12 (training environment)")
    have_webkit || missing_req+=("WebKitGTK 4.1 (the window)")
    have lspci || missing_opt+=("pciutils / lspci (GPU detection; without it CPU wheels are used)")
    have zenity || have kdialog || missing_opt+=("zenity or kdialog (file dialogs)")
    have wl-copy || have xclip || have xsel || missing_opt+=("wl-clipboard or xclip (copy buttons)")
    have ffmpeg || missing_opt+=("ffmpeg (video thumbnails in the showcase)")
    have notify-send || missing_opt+=("libnotify / notify-send (desktop notifications)")
    have gcc || missing_opt+=("gcc and make (some Python packages build from source)")

    if (( ${#missing_req[@]} == 0 && ${#missing_opt[@]} == 0 )); then
        ok "All system dependencies found."
    else
        if (( ${#missing_req[@]} )); then
            warn "Missing REQUIRED dependencies (LoRAMancer will not work fully without them):"
            printf '         - %s\n' "${missing_req[@]}" >&2
        fi
        if (( ${#missing_opt[@]} )); then
            warn "Missing optional dependencies:"
            printf '         - %s\n' "${missing_opt[@]}" >&2
        fi
        warn "Install them system-wide with:  $(pkg_hint)"
    fi
    gpu_report || true
    (( ${#missing_req[@]} == 0 ))
}

download() { # url dest
    if have curl; then
        curl -fL --retry 5 --retry-delay 2 --retry-connrefused --progress-bar -o "$2" "$1"
    elif have wget; then
        wget --tries=5 --waitretry=2 --progress=bar:force -O "$2" "$1"
    else
        die "Need curl or wget to download releases."
    fi
}

fetch_text() { # url
    if have curl; then curl -fsSL --retry 3 --retry-delay 2 --retry-connrefused "$1"; elif have wget; then wget -q --tries=3 -O - "$1"; else die "Need curl or wget."; fi
}

latest_tag() {
    fetch_text "https://api.github.com/repos/${REPO}/releases/latest" 2>/dev/null \
        | grep -m1 '"tag_name"' | sed -E 's/.*"tag_name"[[:space:]]*:[[:space:]]*"([^"]+)".*/\1/' || true
}

# Downloads + verifies + extracts release $1 (tag like v1.2.3) into WORK_DIR/payload.
fetch_release() {
    local tag="$1"
    have tar || die "tar is required."
    WORK_DIR="$(mktemp -d)"
    local name="loramancer-${tag}-${PLATFORM}.tar.gz"
    local base="https://github.com/${REPO}/releases/download/${tag}"
    info "Downloading ${name}"
    download "${base}/${name}" "${WORK_DIR}/${name}"

    if have sha256sum && fetch_text "${base}/${name}.sha256" > "${WORK_DIR}/${name}.sha256" 2>/dev/null; then
        local want got
        want="$(awk '{print $1}' "${WORK_DIR}/${name}.sha256")"
        got="$(sha256sum "${WORK_DIR}/${name}" | awk '{print $1}')"
        [[ "${want}" == "${got}" ]] || die "Checksum mismatch for ${name}; refusing to install."
        ok "Checksum verified."
    else
        warn "Could not verify checksum (sha256sum or .sha256 asset unavailable)."
    fi

    mkdir -p "${WORK_DIR}/payload"
    tar -xzf "${WORK_DIR}/${name}" -C "${WORK_DIR}/payload" --strip-components=1
    [[ -x "${WORK_DIR}/payload/loramancer" ]] || die "Downloaded archive does not look like a LoRAMancer release."
}

# True when this script sits next to a release payload (an extracted tarball), not in the installed copy.
has_payload() {
    [[ -x "${SCRIPT_DIR}/loramancer" && "${SCRIPT_DIR}" != "$(readlink -f "${OPT_DIR}")" ]]
}

# ---------------------------------------------------------------- commands

do_install_payload() { # payload dir
    local src="$1"
    [[ "$(readlink -f "${src}")" != "$(readlink -f "${OPT_DIR}")" ]] \
        || die "Run install from the extracted release tarball, not from the installed copy (use 'update' instead)."

    local previous
    previous="$(installed_version)"

    info "Installing LoRAMancer ${previous:+(replacing v${previous}) }into ${OPT_DIR}"
    mkdir -p "$(dirname "${OPT_DIR}")" "${BIN_DIR}" "${APP_DIR}" "${ICON_SVG_DIR}" "${ICON_PNG_DIR}"

    # Stage next to the target, then swap, so a failed copy never leaves a half install.
    # Only the install folder is replaced: settings, the training venv and models live in ${DATA_DIR}.
    rm -rf "${OPT_DIR:?}.new" "${OPT_DIR:?}.old"
    mkdir -p "${OPT_DIR}.new"
    cp -a "${src}/." "${OPT_DIR}.new/"
    chmod +x "${OPT_DIR}.new/loramancer" "${OPT_DIR}.new/install.sh"
    [[ -d "${OPT_DIR}" ]] && mv "${OPT_DIR}" "${OPT_DIR}.old"
    if ! mv "${OPT_DIR}.new" "${OPT_DIR}"; then
        [[ -d "${OPT_DIR}.old" ]] && mv "${OPT_DIR}.old" "${OPT_DIR}"
        die "Could not move the new version into place; previous version restored."
    fi
    rm -rf "${OPT_DIR:?}.old"

    ln -sf "${OPT_DIR}/loramancer" "${BIN_DIR}/loramancer"
    ln -sf "${OPT_DIR}/install.sh" "${BIN_DIR}/loramancer-install"

    cp "${OPT_DIR}/loramancer.svg" "${ICON_SVG_DIR}/loramancer.svg"
    cp "${OPT_DIR}/loramancer.png" "${ICON_PNG_DIR}/loramancer.png"
    sed "s|__EXEC_PATH__|${BIN_DIR}/loramancer|g" "${OPT_DIR}/loramancer.desktop" > "${APP_DIR}/loramancer.desktop"

    have update-desktop-database && update-desktop-database "${APP_DIR}" 2>/dev/null || true
    have gtk-update-icon-cache && gtk-update-icon-cache -q -t "${PREFIX}/share/icons/hicolor" 2>/dev/null || true

    ok "Installed LoRAMancer v$(installed_version)."
    case ":${PATH}:" in
        *":${BIN_DIR}:"*) ;;
        *) warn "${BIN_DIR} is not on your PATH; add it to launch 'loramancer' from a terminal." ;;
    esac
    if [[ "${LORAMANCER_UPDATE:-}" != "1" ]]; then
        echo "Run 'loramancer' (or find LoRAMancer in your app menu). The training environment is set up from inside the app."
    fi
}

cmd_install() {
    local want=""
    while (( $# )); do
        case "$1" in
            --version) want="v${2#v}"; shift 2 ;;
            *) die "Unknown option: $1" ;;
        esac
    done
    check_arch
    check_deps || true   # informational only

    if [[ -z "${want}" ]] && has_payload; then
        do_install_payload "${SCRIPT_DIR}"
    else
        want="${want:-$(latest_tag)}"
        [[ -n "${want}" ]] || die "Could not find the latest release (no network, or no releases published yet)."
        fetch_release "${want}"
        do_install_payload "${WORK_DIR}/payload"
    fi
}

cmd_update() {
    local check_only=0
    while (( $# )); do
        case "$1" in
            --check) check_only=1; shift ;;
            *) die "Unknown option: $1" ;;
        esac
    done
    check_arch
    local current latest
    current="$(installed_version)"
    [[ -n "${current}" ]] || die "LoRAMancer is not installed; run '$0 install' first."
    latest="$(latest_tag)"
    [[ -n "${latest}" ]] || die "Could not reach GitHub to check for releases."

    if ! version_gt "${latest#v}" "${current}"; then
        ok "LoRAMancer v${current} is up to date."
        return 0
    fi
    info "Update available: v${current} -> ${latest}"
    if (( check_only )); then
        echo "Run '$0 update' to install it."
        return 10   # distinct exit code so scripts can detect "update available"
    fi
    check_deps || true
    fetch_release "${latest}"
    # Hand over to the new release's own installer so install logic stays in step with the version.
    LORAMANCER_UPDATE=1 bash "${WORK_DIR}/payload/install.sh" install
}

cmd_status() {
    local ver
    ver="$(installed_version)"
    if [[ -z "${ver}" ]]; then
        echo "LoRAMancer:  not installed (${OPT_DIR} not found)"
    else
        echo "LoRAMancer:  v${ver}"
        echo "location:    ${OPT_DIR}"
        if [[ -L "${BIN_DIR}/loramancer" && -x "$(readlink -f "${BIN_DIR}/loramancer")" ]]; then
            echo "launcher:    ${BIN_DIR}/loramancer"
        else
            warn "${BIN_DIR}/loramancer is missing or broken (re-run install)."
        fi
        pgrep -x loramancer >/dev/null 2>&1 && echo "app:         running" || echo "app:         not running"
        [[ -d "${DATA_DIR}" ]] && echo "user data:   ${DATA_DIR}" || echo "user data:   none yet"
        [[ -x "${DATA_DIR}/.venv/bin/python" ]] && echo "venv:        ${DATA_DIR}/.venv" || echo "venv:        not set up yet (use Compute Environment in the app)"
        local latest
        latest="$(latest_tag || true)"
        if [[ -z "${latest}" ]]; then
            echo "latest:      unknown (offline or no releases)"
        elif version_gt "${latest#v}" "${ver}"; then
            echo "latest:      ${latest}  <- update available ('loramancer-install update')"
        else
            echo "latest:      ${latest} (up to date)"
        fi
    fi
    echo
    check_deps || true
}

cmd_uninstall() {
    local purge=0
    [[ "${PURGE:-}" == "1" ]] && purge=1
    while (( $# )); do
        case "$1" in
            --purge) purge=1; shift ;;
            *) die "Unknown option: $1" ;;
        esac
    done
    # Only ever delete our own folders: refuse anything that does not look like an install.
    [[ -n "${OPT_DIR}" && "${OPT_DIR}" != "/" && "${OPT_DIR}" != "${HOME}" ]] || die "Refusing to remove '${OPT_DIR}'."
    rm -f "${BIN_DIR}/loramancer" "${BIN_DIR}/loramancer-install" \
          "${APP_DIR}/loramancer.desktop" "${ICON_SVG_DIR}/loramancer.svg" "${ICON_PNG_DIR}/loramancer.png"
    rm -rf "${OPT_DIR:?}" "${OPT_DIR:?}.new" "${OPT_DIR:?}.old"
    have update-desktop-database && update-desktop-database "${APP_DIR}" 2>/dev/null || true
    ok "Uninstalled LoRAMancer."
    if (( purge )); then
        [[ -n "${DATA_DIR}" && "${DATA_DIR}" != "/" && "${DATA_DIR}" != "${HOME}" ]] || die "Refusing to purge '${DATA_DIR}'."
        rm -rf "${DATA_DIR:?}"
        ok "Purged user data directory ${DATA_DIR}."
    else
        echo "User data in ${DATA_DIR} (settings, training venv, LoRA library) was preserved (use --purge to remove it too)."
    fi
}

main() {
    local cmd="${1:-}"
    [[ $# -gt 0 ]] && shift
    case "${cmd}" in
        install)   cmd_install "$@" ;;
        update)    cmd_update "$@" ;;
        status)    cmd_status "$@" ;;
        uninstall) cmd_uninstall "$@" ;;
        deps)      check_deps ;;
        ""|-h|--help|help) usage ;;
        *) usage; die "Unknown command: ${cmd}" ;;
    esac
}

# Single exit point: bash has parsed the whole script, so 'uninstall' can safely delete this file.
main "$@"
exit $?
