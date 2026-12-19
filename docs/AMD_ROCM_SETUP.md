# AMD ROCm Setup (Linux)

LoRAMancer detects your GPU with `lspci` (and `/sys/class/drm` / `nvidia-smi` for VRAM) and installs PyTorch from the matching official wheel index into its own `~/.loramancer/.venv`.

| Detected | PyTorch index |
|---|---|
| AMD Radeon | `https://download.pytorch.org/whl/rocm7.2` |
| NVIDIA | `https://download.pytorch.org/whl/cu128` |
| Intel Arc / Data Center | `https://download.pytorch.org/whl/xpu` |
| anything else (incl. integrated graphics, VMs) | `https://download.pytorch.org/whl/cpu` |

With several GPUs the one with the most VRAM wins, so a discrete card beats an integrated one. Force a vendor with `LORAMANCER_GPU_VENDOR=amd|nvidia|intel|cpu`. Change the index (for example `rocm6.4` for older cards) under **Settings, GPU & PyTorch Wheels**, or use the preset menu in **Environment Setup**.

## AMD prerequisites

1. **ROCm driver stack** installed from your distribution (`rocminfo` must work). The PyTorch ROCm wheels bring their own userspace libraries, but the kernel driver and permissions are yours.
2. Your user in the `render` and `video` groups: `sudo usermod -aG render,video $USER`, then log out and in.
3. Python 3.12 and git.

`loramancer-install status` (or `./loramancer.sh doctor`) checks all of this and says what is missing.

## Runtime environment

When training on AMD, LoRAMancer sets these, unless already set in your environment:

| Variable | Default | Note |
|---|---|---|
| `HSA_OVERRIDE_GFX_VERSION` | `11.0.0` | RDNA3 (RX 7000). Use `10.3.0` for RDNA2 (RX 6000). |
| `PYTORCH_ROCM_ARCH` | `native` | |
| `TORCH_ROCM_AOTRITON_ENABLE_EXPERIMENTAL` | `1` | |
| `HIP_FORCE_DEV_KERNARG` | `1` | |
| `PYTORCH_ALLOC_CONF` | `garbage_collection_threshold:0.8,max_split_size_mb:512` | |

These mirror the ComfyUI setup script, so a card that runs ComfyUI will run training.

## Reusing a ComfyUI install

In **Environment Setup**, pick your `comfyui.sh` or `~/.config/comfyui/config`. LoRAMancer reads `COMFYUI_HOME`, `COMFYUI_PATH` and `PYTHON_VERSION` and finds the existing `venv-<version>`.
