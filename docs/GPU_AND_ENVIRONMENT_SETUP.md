# Universal GPU & Environment Provisioning

## Overview

LoRAMancer features **Universal Multi-Vendor GPU Acceleration**, automatically detecting your host graphics hardware and dynamically provisioning an isolated Python 3.12 `.venv` with the exact hardware-accelerated PyTorch distribution matching your setup.

---

## Supported Accelerators & Distributions

| Hardware Vendor | Accelerator Target | PyTorch Index |
| :--- | :--- | :--- |
| **NVIDIA** (GeForce, RTX, Quadro, Tesla) | CUDA 12.8 | `https://download.pytorch.org/whl/cu128` |
| **AMD** (Radeon RX 7000/6000, Radeon Pro) | ROCm 7.2 | `https://download.pytorch.org/whl/rocm7.2` |
| **Intel** (Arc, Data Center GPU Flex / Max) | Intel XPU | `https://download.pytorch.org/whl/xpu` |
| **CPU / Fallback** (incl. integrated graphics) | CPU | `https://download.pytorch.org/whl/cpu` |

---

## Automated Hardware Detection Workflow

When provisioning or validating the training environment (`AmdVenvProvisioner`):
1. **Hardware probe**: `lspci` lists display adapters; VRAM comes from `nvidia-smi` (NVIDIA) or `/sys/class/drm/card*/device/mem_info_vram_total` (AMD). Virtual adapters are ignored. This is the same approach as the ComfyUI setup script.
2. **Vendor selection**: the adapter with the most VRAM wins. Override with `LORAMANCER_GPU_VENDOR=amd|nvidia|intel|cpu`.
3. **Dedicated virtual environment**: `python3.12 -m venv ~/.loramancer/.venv` (falls back to 3.11, then `python3`).
4. **Base tooling upgrade**: `pip`, `setuptools`, `wheel`.
5. **Hardware-matched PyTorch**: `pip install torch torchvision torchaudio --index-url <index for the detected vendor>`. Each vendor's index URL and package spec can be changed, or replaced by custom wheel URLs, in **Settings, GPU & PyTorch Wheels**.
6. **AI-Toolkit requirements** are then installed without `--upgrade`, so the hardware-specific PyTorch build is preserved.

---

## Vendor-Specific PyTorch Wheel Configuration & Customization

Under **Settings, GPU & PyTorch Wheels** each vendor has a panel with the index URL, package specification, an optional "custom wheels" mode (space-separated URLs or local `.whl` paths), a reachability test, and a reset-to-defaults button.

## ComfyUI Environment Ingestion

If you already have a working ComfyUI install made with `comfyui.sh`:
1. Open **Environment Setup** (`/environment`).
2. Select `comfyui.sh` or `~/.config/comfyui/config`.
3. LoRAMancer reads `COMFYUI_HOME`, `COMFYUI_PATH` and `PYTHON_VERSION`, finds the ComfyUI checkout and its `venv-<version>`, and reuses that Python.

---

## User Data & Home Directory Isolation

All mutable data lives in `~/.loramancer` (override with `LORAMANCER_DATA`), never in the install directory, so updates cannot remove it:
- **Dedicated `.venv`** at `~/.loramancer/.venv`. The system Python is never modified.
- **AI-Toolkit** at `~/.loramancer/tools/ai-toolkit`.
- **Isolated caches**: `TEMP`/`TMP`/`TMPDIR` -> `~/.loramancer/cache/temp`, `PIP_CACHE_DIR` -> `.../cache/pip`, `HF_HOME` -> `.../cache/huggingface` (or the path set in Settings), `TORCH_HOME` -> `.../cache/torch`.
- **User site-packages disabled**: `PYTHONNOUSERSITE=1` and `pip install --no-user` on all subprocess runs.

---

## NVIDIA CUDA Native "Super Studio" & Distributed Architecture Note

### NVIDIA Zero-Patch Execution
On Linux **no runtime patching of PyTorch is needed for any vendor**:
- **Pure Upstream PyTorch**: When an NVIDIA GPU is detected, LoRAMancer provisions standard official CUDA 12.8 (`https://download.pytorch.org/whl/cu128`).
- **Zero Workarounds**: No metadata shims or torchao workarounds are applied. It runs pure native CUDA, delivering the full capabilities of the underlying `ai-toolkit` engine.
- **Unified Super Studio**: All advanced tooling—including the Curate Studio with Ollama vision auto-tagging, Easy Use Wizard, ComfyUI Test Studio, SVD Rank Surgery, Gene Therapy outlier pruning, Cosine Visual Diff, and AI Benchmark Sweet Spot matrix—runs at peak native performance on NVIDIA cards.

### Target Audience & Distributed Training Considerations
- **Current Creator & Hobbyist Focus**: LoRAMancer is primarily designed around the single-GPU creator and hobbyist workflow. It employs a **sequential single-GPU queue** with pre-flight VRAM estimation and Out-Of-Memory (OOM) protection to guarantee system stability on consumer workstations.
- **Client/Server Remote Studio**: Distributed control is supported via the **Client Mode** and Progressive Web App (PWA), allowing users on laptops, mobile devices, Macs, or secondary PCs to remotely dispatch and monitor jobs running on a dedicated AI PC over LAN, WAN, or VPN.
- **Multi-GPU Parallelism (DDP / FSDP / Clusters)**: As LoRAMancer garners wider adoption among power users, full multi-GPU parallel distribution (such as multi-card DDP, FSDP, or multi-node cluster slicing via `torchrun` and Hugging Face `accelerate`) represents a natural future architectural expansion beyond the current single-GPU execution paradigm.

