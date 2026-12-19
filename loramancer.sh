#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
VERSION="$(tr -d '[:space:]' < "${ROOT_DIR}/VERSION" 2>/dev/null || echo "1.0.0")"

usage() {
    cat <<USAGE
LoRAMancer v${VERSION} - LoRA training studio (Linux)

Usage: ./loramancer.sh <command>

Commands:
  build       Build the solution
  test        Run the unit tests
  run         Launch LoRAMancer from source
  publish     Publish a self-contained linux-x64 build to dist/
  install     Publish and install into ~/.local (user level, no root)
  uninstall   Remove the local installation (add --purge to also delete ~/.loramancer)
  doctor      Check runtime dependencies and detect the GPU / PyTorch wheel index
  help        Show this help message
USAGE
}

have_webkit() {
    local f
    for f in /usr/lib*/libwebkit2gtk-4.1.so* /usr/lib/*/libwebkit2gtk-4.1.so* /usr/local/lib*/libwebkit2gtk-4.1.so*; do
        [[ -e "${f}" ]] && return 0
    done
    return 1
}

detect_pkg_hint() {
    local id="" like=""
    if [[ -r /etc/os-release ]]; then
        id="$(. /etc/os-release; echo "${ID:-}")"; like="$(. /etc/os-release; echo "${ID_LIKE:-}")"
    fi
    case " ${id} ${like} " in
        *" opensuse"*|*" suse"*) echo "sudo zypper install -y git python312 pciutils zenity libwebkit2gtk-4_1-0 ffmpeg" ;;
        *" debian"*|*" ubuntu"*) echo "sudo apt-get install -y git python3 python3-venv pciutils zenity libwebkit2gtk-4.1-0 ffmpeg" ;;
        *" fedora"*|*" rhel"*)   echo "sudo dnf install -y git python3 pciutils zenity webkit2gtk4.1 ffmpeg" ;;
        *" arch"*)               echo "sudo pacman -S --needed git python pciutils zenity webkit2gtk-4.1 ffmpeg" ;;
        *)                       echo "Install git, python 3.12, pciutils, zenity or kdialog, WebKitGTK 4.1 and ffmpeg" ;;
    esac
}

cmd_doctor() {
    echo "=== LoRAMancer System Diagnostics ==="
    for tool in dotnet git python3 python3.12 lspci zenity kdialog ffmpeg wl-copy xclip notify-send; do
        if command -v "$tool" >/dev/null 2>&1; then
            echo "  [OK]   $tool -> $(command -v "$tool")"
        else
            echo "  [MISS] $tool"
        fi
    done
    if have_webkit; then
        echo "  [OK]   WebKitGTK 4.1"
    else
        echo "  [MISS] WebKitGTK 4.1"
    fi

    echo
    echo "=== GPU / PyTorch wheels ==="
    gpu_report
    echo
    echo "Install missing tools with:"
    echo "  $(detect_pkg_hint)"
}

# Same detection the app uses: lspci vga/3d/display lines -> official PyTorch wheel index.
gpu_report() {
    local line
    line="$(lspci 2>/dev/null | grep -iE 'vga|3d controller|display controller' | head -n1 || true)"
    if [[ -z "${line}" ]]; then
        echo "  No GPU found (is lspci installed?) -> https://download.pytorch.org/whl/cpu"
        return 0
    fi
    echo "  ${line#* }"
    if grep -qi 'nvidia' <<<"${line}"; then
        echo "  Vendor: NVIDIA -> https://download.pytorch.org/whl/cu128"
        command -v nvidia-smi >/dev/null 2>&1 || echo "  [WARN] nvidia-smi not found: install the NVIDIA driver."
    elif grep -qiE 'advanced micro|\bAMD\b|radeon' <<<"${line}"; then
        echo "  Vendor: AMD -> https://download.pytorch.org/whl/rocm7.2"
        command -v rocminfo >/dev/null 2>&1 || echo "  [WARN] rocminfo not found: install the ROCm driver stack (https://rocm.docs.amd.com)."
        id -nG | grep -qE '\b(render|video)\b' || echo "  [WARN] user is not in the 'render'/'video' group (needed for GPU access)."
    elif grep -qi 'intel' <<<"${line}" && grep -qiE 'arc|data center|flex' <<<"${line}"; then
        echo "  Vendor: Intel Arc -> https://download.pytorch.org/whl/xpu"
    else
        echo "  Vendor: unsupported/integrated -> https://download.pytorch.org/whl/cpu"
    fi
}

cmd_build()   { dotnet build "${ROOT_DIR}/LoRAMancer.slnx"; }
cmd_test()    { dotnet test "${ROOT_DIR}/tests/LoRAMancer.Tests/LoRAMancer.Tests.csproj" --verbosity minimal; }
cmd_run()     { dotnet run --project "${ROOT_DIR}/src/LoRAMancer.App/LoRAMancer.App.csproj"; }

cmd_publish() {
    # VERSION is the single source of truth; stamp it into the assembly.
    local ver_args=("-p:Version=${VERSION}" "-p:AssemblyVersion=${VERSION}.0" "-p:FileVersion=${VERSION}.0" "-p:InformationalVersion=${VERSION}")
    local out_dir="${ROOT_DIR}/dist/linux-x64"
    rm -rf "${out_dir:?}"
    mkdir -p "${out_dir}"
    echo "Publishing LoRAMancer..."
    dotnet publish "${ROOT_DIR}/src/LoRAMancer.App/LoRAMancer.App.csproj" \
        -c Release -r linux-x64 --self-contained true "${ver_args[@]}" \
        -p:PublishSingleFile=false -o "${out_dir}/loramancer"
    echo "Published to ${out_dir}"
}

cmd_install() {
    cmd_publish
    local stage="${ROOT_DIR}/dist/loramancer-local-stage"
    rm -rf "${stage:?}"
    mkdir -p "${stage}"
    cp -r "${ROOT_DIR}/dist/linux-x64/loramancer/"* "${stage}/"
    cp "${ROOT_DIR}/packaging/"{loramancer.desktop,loramancer.svg,loramancer.png,install.sh} "${stage}/"
    echo "${VERSION}" > "${stage}/VERSION"
    chmod +x "${stage}/loramancer" "${stage}/install.sh"
    "${stage}/install.sh" install
    rm -rf "${stage:?}"
}

cmd_uninstall() { bash "${ROOT_DIR}/packaging/install.sh" uninstall "${1:-}"; }

case "${1:-help}" in
    build)     cmd_build ;;
    test)      cmd_test ;;
    run)       cmd_run ;;
    publish)   cmd_publish ;;
    install)   cmd_install ;;
    uninstall) cmd_uninstall "${2:-}" ;;
    doctor)    cmd_doctor ;;
    help|-h|--help) usage ;;
    *) echo "Unknown command: $1"; usage; exit 1 ;;
esac
