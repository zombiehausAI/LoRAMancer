# LoRAMancer 🪄

[![Release](https://github.com/zombiehausAI/LoRAMancer/actions/workflows/release.yml/badge.svg)](https://github.com/zombiehausAI/LoRAMancer/actions/workflows/release.yml)
[![CI](https://github.com/zombiehausAI/LoRAMancer/actions/workflows/ci.yml/badge.svg)](https://github.com/zombiehausAI/LoRAMancer/actions/workflows/ci.yml)
[![Platform](https://img.shields.io/badge/Platform-Linux-FCC624?logo=linux&logoColor=black)](#requirements--quickstart)
[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![License](https://img.shields.io/badge/License-MIT-brightgreen)](LICENSE)
[![Ko-fi](https://img.shields.io/badge/Ko--fi-Support-FF5E5B?logo=ko-fi&logoColor=white)](https://ko-fi.com/zombiehaus)

<p align="left">
  <a href="https://github.com/zombiehausAI/LoRAMancer/releases/latest">
    <img src="https://img.shields.io/badge/Download-Linux%20(.tar.gz)-FCC624?style=for-the-badge&logo=linux&logoColor=black" alt="Download Linux tarball" />
  </a>
</p>

> [!NOTE]
> **Linux is the supported platform.** The Windows (MAUI) version is frozen on the [`windows`](https://github.com/zombiehausAI/LoRAMancer/tree/windows) branch and is no longer tested or maintained.

**LoRAMancer** is a production-grade, highly responsive desktop LoRA Manager, Configuration Cloner, and Training Orchestrator application targeting **.NET 10 (Blazor in a native Photino window)** on Linux, with cross-platform **Remote Web UI** capabilities and universal hardware acceleration across **NVIDIA CUDA**, **AMD ROCm**, **Intel XPU**, and **CPU**.

> [!NOTE]
> **Project Context & Disclaimer**:
> - **Solo Developer Side Project**: LoRAMancer is an independent side project created and maintained by a single developer. Due to full-time work and outside commitments, I'm unable to dedicate full-time hours to it—updates, bug fixes, and maintenance happen as personal time permits. Your patience and understanding are greatly appreciated!
> - **Proof of Concept**: This application, setup scripts and technical documentation represent an early **proof of concept**. It has been tested on local AMD hardware (Radeon RX 7000 series) on openSUSE Tumbleweed; GPU drivers, distributions and desktop environments differ, so what works in one environment may need adjustments in yours. Community feedback, issue reports, and real-world testing are warmly welcomed!
> - **AI-Assisted Development**: This application and its documentation were created with AI assistance. In the spirit of complete transparency: if you prefer not to use AI-assisted code, please feel free to pass on this project.

---

## What LoRAMancer Does

LoRAMancer streamlines the entire LoRA lifecycle for AI creators:

1. **Multi-Library Management, Organizer & Collections**: Index thousands of `.safetensors` models into an instant, SQLite-backed library (`~/.loramancer/loramancer_studio.db`). Seamlessly auto-migrates from legacy `loras.db` with zero data loss, supports bidirectional PostgreSQL sync, database export/backups, and cross-installation database importing with automated schema parity resolution. Organize models across independent named libraries, convert subfolders into libraries with one click, physically move LoRAs (and companion previews) across libraries with "Move to Library...", group models into arbitrary virtual user-defined Collections without moving files, search globally, and view auto-discovered companion preview thumbnails with zero UI freezing.
2. **Hyperparameter Recipe Cloning & Favorite Presets**: Inspect and borrow proven mathematical settings (rank, alpha, learning rates, optimizer, epochs) from any donor LoRA, or save your own custom configurations as favorite recipes stored as portable JSON files in your settings (`~/.loramancer/training_recipes/`). Select your favorites anytime from a dropdown when training new LoRAs alongside calibrated presets for FLUX.1, SDXL, Pony, Illustrious, SD 1.5, SD 3.5, and Chroma (including ultra-low rank character likeness presets, zero-bleed clothing & attire isolation presets, multi-concept environment & game world recipes, and artistic style & aesthetic presets). See the [LoRA Hyperparameters & Calibration Guide](docs/HYPERPARAMETER_GUIDE.md) for full architectural breakdowns and best practices.
3. **Automated AI-Toolkit Orchestration & Recipe Studio**: Dedicated Stage 2 Recipe Studio (`/recipe`) with auxiliary LoRA conditioning (residual delta training), built-in presets (Characters, Styles, Concepts, Clothing), dataset health auditing, live hardware estimators, sequential single-GPU training queue, and background execution with desktop-wide single-instance protection.
4. **Permanent Training History & Vault**: Keep permanent records of all training runs, prompt triggers, loss curves, and configurations without cloud retention limits.
5. **Universal Hardware Provisioning**: Automated detection and provisioning of hardware-matched PyTorch environments for AMD ROCm, NVIDIA CUDA, Intel XPU, and CPU.
6. **Remote Control & Public Serving**: Embedded Kestrel network server and Cloudflare Quick Tunnels to monitor training and manage LoRAs from any browser or mobile PWA with 1:1 desktop parity (Curate Studio with in-place Ollama vision auto-tagging, Easy Use Wizard, Chop-Shop anatomical grafting, Diagnostic Lab, and ComfyUI testing).
7. **In-App Document Viewer & Theme Engine**: Read full system documentation directly inside the application, and customize your workspace with high-contrast dark themes and importable/exportable JSON palettes.
8. **One-Click ComfyUI Test Studio**: Automatically generate prompt graphs for FLUX.1, SDXL, and SD 1.5, deploy LoRAs locally via symlinks (or remote LAN/WAN multipart uploads), stream WebSocket sampling progress, and render test outputs directly inside LoRAMancer.
9. **Dataset Curator & Batch Caption Studio**: Tag frequency analysis, mass find/replace across `.txt` captions, trigger word prefixing/suffixing with automatic backups, single-image and mass dataset caption wiping to start fresh, aspect ratio bucketing distribution auditing, and an integrated **Ollama Vision Cleanser** to audit local or foreign datasets (detecting watermarks, blurriness, non-photographic CGI, or meme artifacts) with non-destructive quarantine into `_quarantine/`.
10. **LoRA Surgery Studio (SVD, Merging & Extraction)**: Compress high-rank LoRAs down to compact ranks (16/32) using truncated SVD, merge pairs of LoRAs with linear interpolation, and extract instant ~30MB LoRAs directly from full fine-tuned checkpoints ($\Delta W = W_{ft} - W_{base}$) with zero training.
11. **LoRA Gene Therapy (Layer Energy Heatmap & Outlier Pruning)**: Calculate Frobenius weight norms ($\| \Delta W \|_F$) across every transformer/UNet block, detect toxic outliers causing color burn or style bleed, and surgically attenuate or zero-out defective layers without retraining.
12. **LoRA Visual Diff Inspector**: Compare two LoRAs side-by-side with high-dimensional weight angle cosine similarity drift across every tensor, identifying subtle fine-tuning drift vs heavy divergence alongside recipe hyperparameter diffs.
13. **Semantic Collision Radar & Anti-Bleed Token Synthesizer**: Detect lexical collisions between proposed trigger words and the base model's CLIP/T5 vocabulary priors to prevent concept bleed; synthesize zero-collision phonetic tokens (e.g. `ohwx`, `v9x`) and cleanse entire datasets in one click.
14. **Automated AI Benchmark Matrix (Sweet Spot Finder)**: Automatically evaluate multiple epoch checkpoints across a 4-part visual battery (likeness, style flexibility, bleed stress, composition) via ComfyUI, plot the learning curve, and pinpoint the optimal checkpoint before overfitting occurs.
15. **TensorBoard & Pre-Flight OOM Protection**: Dry-run hardware estimation comparing model requirements against detected GPU VRAM to prevent driver crashes, paired with 1-click TensorBoard launch.
16. **Creative Studio Pipeline**: Cohesive production studio flow spanning Curate (`/curate`), Recipe Prep (`/recipe`), Train & Forge (`/training`), Lab (`/lab`), Test (`/test`), and Vault (`/`) with auto-persisted concept session state.
17. **SVD Spectral Energy Decay & Overbake Radar**: SVD analysis measuring singular value monopolization ($\sigma_1$), Frobenius norms, and Shannon spectral entropy to diagnose overbaking and auto-audit multi-epoch checkpoints.
18. **LoRA Ghost Hunter & Style Decoupler**: Gram-Schmidt orthogonal repulsion to purge bad traits/artifacts from donor models, and cross-attention attenuation to isolate character identity from art style bleed.
19. **Forensic Reverse-Engineering & De-Anonymizer**: Reconstructs base architectures, effective rank/alpha scaling ratios, trained trigger keywords, and training recipes from raw weights.
20. **Multi-Provider Metadata Lookup & Gap-Filling**: Queries Civitai (SHA-256), Hugging Face Hub (model cards, tags, and README `instance_prompt`), and Danbooru (tag frequency classification) to enrich LoRAs with trigger words, previews, and descriptions. Completely open and free by default, with optional API keys in Settings to unlock private models and higher rate limits.
21. **Extensible Plugin Ecosystem & Post-Forge Showcase**: Modular C# and Python plugin architecture with dedicated UI Slots (`StudioWorkshop`, `StudioModalTools`, `PostForge`). Ships with built-in extensions for **Ollama Vision LoRA Tagger** and **Civitai LoRA Updater**, plus a dedicated **Post-Forge Showcase** gallery for output inspection.
22. **Native ComfyUI-Zombiehaus Integration**: 1st-class integration with **[ComfyUI-Zombiehaus](https://github.com/zombiehausAI/ComfyUI-Zombiehaus)**, the modular ComfyUI node suite maintained by Zombiehaus AI. LoRAMancer's Post-Forge Showcase and ComfyUI Studio natively decode multi-CLIP prompts (`ZombiehausMultiCLIPTextEncode`), text branches (`ZombiehausTextEditor`), Ollama prompt refiners, and power LoRA loader stacks directly from PNGs, JPEGs (EXIF `ImageDescription`), and WebP (Adobe XMP `<dc:description>`), complete with dedicated **ComfyUI (Zombiehaus)** verification badging and 1-click preview thumbnail assignment back to your LoRA library.
23. **Native Multi-Provider Image Harvester**: Concurrent dataset image discovery and harvesting engine in pure C# (.NET 10). Selectively highlight providers via pills, search all enabled providers or custom subsets concurrently in parallel, filter categories (Boorus, General, Scrapers), audit with Ollama vision models, and export directly to Stage 1 Curate & Caption. See the [Native Image Harvester Guide](docs/IMAGE_HARVESTER.md) for full details.

---

## Screenshots

Captured on Linux (KDE Wayland, AMD Radeon) with demo data.

![LoRA Library & Visual Browser: cards with base model, dim/alpha, learning rate and steps read from each file](docs/screenshots/vault.png)

<table>
<tr>
<td width="50%"><img src="docs/screenshots/recipe.png" alt="Recipe Studio: configure an ai-toolkit training recipe"><br><sub><b>Recipe Studio</b>: build and launch ai-toolkit training recipes</sub></td>
<td width="50%"><img src="docs/screenshots/environment.png" alt="Environment: GPU detection and PyTorch wheel selection"><br><sub><b>Environment</b>: GPU detection and the matching PyTorch wheels</sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/post-forge.png" alt="Post-Forge Showcase: generation gallery"><br><sub><b>Post-Forge Showcase</b>: browse and tag your generations</sub></td>
<td width="50%"><img src="docs/screenshots/settings.png" alt="Settings: per-vendor PyTorch wheel profiles"><br><sub><b>Settings</b>: per-vendor wheel profiles (ROCm, CUDA, XPU, CPU)</sub></td>
</tr>
</table>

---

## Companion Ecosystem: ComfyUI-Zombiehaus 🌊

LoRAMancer works hand-in-hand with **[ComfyUI-Zombiehaus](https://github.com/zombiehausAI/ComfyUI-Zombiehaus)**, our open-source modular node suite for ComfyUI.

### The Relationship:
- **Creative Generation in ComfyUI**: Zombiehaus handles high-precision modular generation inside ComfyUI—featuring multi-CLIP text encoding (layering up to 4 CLIP inputs with independent enable switches), dual-channel positive/negative text editors, Ollama prompt refiners, audio generation (`ZombiehausAceStepAudio`), and power multi-LoRA loaders.
- **Embedded Recipe Preservation**: When Zombiehaus saves outputs via `ZombiehausSaveImage`, it embeds full prompt graphs and node settings into PNG `PngInfo`, JPEG EXIF (`ImageDescription`), and WebP Adobe XMP metadata packets.
- **Saved Prompts Manager & Preset Loader**: LoRAMancer features a two-way saved prompt manager fully compatible with Zombiehaus's updated JSON prompt placement and schema (`type`, `category`, `positive`, `negative`). Files are organized into dedicated `prompts/` and `songs/` subdirectories with automatic startup migration of legacy loose files. Insert saved presets directly into prompt fields via dropdown in both the Stage 4 Test Studio and the ComfyUI Interactive Test Studio, or enter freeform prompts anytime. Users can customize the storage location in Settings (General & Paths), defaulting to the user's home settings directory (`~/.loramancer/saved_prompts/`), with 1-click saving and pre-packaged default presets ready right out of the box.
- **Multi-LoRA Stacking in ComfyUI Inference**: Test combinations of stylized or character LoRAs by stacking auxiliary LoRAs directly into your inference runs. LoRAs can be sourced from either detected ComfyUI installations or your permanent LoRAMancer library (with automated 1-click deployment / symlinking), complete with independent strength sliders and dynamic graph chaining.
- **Full-Lifecycle Inspection in LoRAMancer**: LoRAMancer's **Post-Forge Showcase** automatically scans these outputs, extracts complex multi-clip prompts, identifies all injected LoRAs, and badges the media as **`ComfyUI (Zombiehaus)`**. Creators can instantly assign any generated image as a permanent preview thumbnail for their trained LoRAs or bounce prompts back into LoRAMancer's Stage 4 ComfyUI Test Studio.

---

Comprehensive guides and architectural specifications are located in the [`docs/`](docs/) folder and can also be viewed directly inside the application under the **Documentation** tab:

- 📖 [Comprehensive Features & Subsystems Reference](docs/FEATURES_OVERVIEW.md)
- 🎛️ [LoRA Training Hyperparameters & Options Guide](docs/HYPERPARAMETER_GUIDE.md)
- 📚 [LoRA Library & Multi-Library Browser Guide](docs/LORA_LIBRARY_BROWSER.md)
- 🧙 [Easy Use Training Wizard & Estimators](docs/TRAINING_WIZARD.md)
- ⚡ [Universal GPU & Environment Provisioning (ROCm / CUDA / Intel / CPU)](docs/GPU_AND_ENVIRONMENT_SETUP.md)
- 🔴 [AMD ROCm Setup (Linux)](docs/AMD_ROCM_SETUP.md)
- 🌐 [Remote Training, PWA Web App & Public Internet Serving](docs/REMOTE_TRAINING.md)
- 🏛️ [Permanent LoRA Training History & Vault](docs/HISTORY_AND_VAULT.md)
- 🌐 [Native C# Image Harvester & Dataset Discovery](docs/IMAGE_HARVESTER.md)
- 🎨 [Post-Forge Showcase & Generation Gallery](docs/POST_FORGE_SHOWCASE.md)
- 🔌 [Plugin System Guide (C# & Python Extensions)](docs/PLUGINS.md)
- 🏗️ [Architecture Overview & Core Data Flows](docs/ARCHITECTURE.md)
- 📦 [Installation, Packaging & Updates](docs/INSTALLER_AND_UPDATES.md)

## Requirements & Quickstart

- **Operating System**: Linux x86_64 with a desktop session (X11 or Wayland). Developed on openSUSE Tumbleweed. A modern web browser for remote clients.
- **System packages**: `git`, Python 3.12, WebKitGTK 4.1, `pciutils`, and `zenity` or `kdialog`. `./loramancer.sh doctor` lists what is missing and the install command for your distribution.
- **GPU Acceleration**: NVIDIA, AMD (ROCm) or Intel Arc, with CPU fallback. The GPU is detected with `lspci` and PyTorch is installed from the matching official wheel index (`rocm7.2`, `cu128`, `xpu`, `cpu`). AMD and NVIDIA need their driver stack installed. See [AMD ROCm Setup](docs/AMD_ROCM_SETUP.md).

### Install (home directory, no root)

```bash
curl -fsSL https://github.com/zombiehausAI/LoRAMancer/releases/latest/download/install.sh | bash -s -- install
loramancer            # or find LoRAMancer in your app menu
```

Everything goes under `~/.local` (app in `~/.local/opt/loramancer`) and your data under `~/.loramancer`, so updates never touch your library or training environment:

```bash
loramancer-install status | update | uninstall [--purge]
```

See [Installation, Packaging & Updates](docs/INSTALLER_AND_UPDATES.md) for all options.

### Building & Running from source

```bash
./loramancer.sh doctor     # check tools, detect GPU and PyTorch wheel index
./loramancer.sh run        # run from source
./loramancer.sh test       # unit tests
./loramancer.sh install    # publish and install into ~/.local
./build-installer.sh targz # release tarball in dist/
```

### Continuous Integration & Release Pipeline

GitHub Actions runs CI on pull requests and publishes a release whenever `VERSION` is bumped on `main`. See the [CI/CD & Release Pipeline Documentation](docs/CI_CD.md).

## Development Transparency

This project and its accompanying utilities were developed with AI assistance (*Assisted by AI, for AI*). We believe in open transparency: if you prefer not to use or engage with AI-assisted software, please be aware before installing, evaluating, or running this application.

## Acknowledgements & Credits

LoRAMancer stands on the shoulders of incredible open-source projects and communities:

- **[ComfyUI](https://github.com/comfyanonymous/ComfyUI)** — The powerful, modular node-based visual inference engine powering interactive test canvas generation, live sampling streams, and automated benchmark matrices.
- **[ai-toolkit](https://github.com/ostris/ai-toolkit)** (by ostris) — The state-of-the-art training suite orchestrating LoRAMancer's multi-architecture fine-tuning, training queues, and LoRA surgery extraction pipelines.
- **[Ollama](https://github.com/ollama/ollama)** — Fast, lightweight local LLM and vision model runtime powering local image captioning and concept tagging in the Dataset Curator Studio.
- **[PyTorch](https://github.com/pytorch/pytorch)** & **[AMD ROCm](https://rocm.docs.amd.com/)** — Universal deep learning framework and compute platform providing hardware acceleration across AMD Radeon, NVIDIA CUDA, Intel Arc, and CPU.
- **[MudBlazor](https://mudblazor.com/)** — The Material Design component framework powering LoRAMancer's high-contrast desktop interface and responsive remote web client.
- **[Civitai](https://civitai.com/)** — Community model repository whose public API provides automated metadata enrichment, trigger keyword detection, and preview caching.
- **[Hugging Face Hub](https://huggingface.co/)** — Universal open-source machine learning hub used for model card and README `instance_prompt` trigger word extraction and weights discovery.
- **[Danbooru](https://danbooru.donmai.us/)** — Open anime/art tagging platform whose public classification API isolates character, series, and artist tokens from raw `ss_tag_frequency` training headers.
- **[Cloudflare Quick Tunnels](https://github.com/cloudflare/cloudflared)** — Secure zero-configuration tunnels providing encrypted remote studio access across LAN and WAN without manual port forwarding.

## Support & Contributions

If you find LoRAMancer helpful for your AI workflows, training setups, or ROCm research, consider supporting ongoing development:

[![Support me on Ko-fi](https://ko-fi.com/img/githubbutton_sm.svg)](https://ko-fi.com/zombiehaus)

## License

This project is licensed under the MIT License - see [LICENSE](LICENSE) for details.

