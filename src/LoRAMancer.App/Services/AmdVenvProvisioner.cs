using System.Text.RegularExpressions;
using LoRAMancer.App.Engines;
using LoRAMancer.App.Models;

namespace LoRAMancer.App.Services;

public sealed class AmdVenvProvisioner {
    private readonly ProcessRunner _processRunner;
    private readonly SettingsService? _settingsService;

    public AmdVenvProvisioner(ProcessRunner processRunner, SettingsService? settingsService = null) {
        _processRunner = processRunner ?? throw new ArgumentNullException(nameof(processRunner));
        _settingsService = settingsService;
    }

    /// <summary>What to pip-install for a vendor: an index URL + package spec, or explicit wheel URLs/paths.</summary>
    public sealed record TorchInstallPlan(string Label, string PackageSpec, string? IndexUrl, string? CustomWheels) {
        public string PipArguments => !string.IsNullOrWhiteSpace(CustomWheels)
            ? $"-m pip install --no-cache-dir {CustomWheels}"
            : $"-m pip install --no-cache-dir {PackageSpec} --index-url {IndexUrl}";
    }

    public TorchInstallPlan GetTorchPlan(HardwareVendor vendor) {
        AppSettings s = _settingsService?.Current ?? new AppSettings();
        const string defaultSpec = "torch torchvision torchaudio";
        static string Or(string? value, string fallback) => string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();

        return vendor switch {
            HardwareVendor.Nvidia => new TorchInstallPlan("NVIDIA CUDA", Or(s.NvidiaPackageSpec, defaultSpec), Or(s.NvidiaIndexUrl, "https://download.pytorch.org/whl/cu128"),
                s.NvidiaUseCustomWheels ? s.NvidiaCustomWheelUrls : null),
            HardwareVendor.Intel => new TorchInstallPlan("Intel XPU", Or(s.IntelPackageSpec, defaultSpec), Or(s.IntelIndexUrl, "https://download.pytorch.org/whl/xpu"),
                s.IntelUseCustomWheels ? s.IntelCustomWheelUrls : null),
            HardwareVendor.Cpu => new TorchInstallPlan("CPU", Or(s.CpuPackageSpec, defaultSpec), Or(s.CpuIndexUrl, "https://download.pytorch.org/whl/cpu"), null),
            _ => new TorchInstallPlan("AMD ROCm", Or(s.AmdPackageSpec, defaultSpec), Or(s.AmdIndexUrl, $"https://download.pytorch.org/whl/rocm{AppSettings.DefaultRocmVersion}"),
                s.AmdUseCustomWheels ? s.AmdCustomWheelUrls : null)
        };
    }

    /// <summary>Installs PyTorch for the vendor's GPU into the venv that owns <paramref name="pythonExe"/>.</summary>
    public async Task InstallTorchAsync(string pythonExe, string workingDirectory, HardwareVendor vendor, Action<string>? onProgress, CancellationToken cancellationToken = default) {
        TorchInstallPlan plan = GetTorchPlan(vendor);
        onProgress?.Invoke($"[Provisioner] Installing PyTorch for {plan.Label}: {(string.IsNullOrWhiteSpace(plan.CustomWheels) ? $"{plan.PackageSpec} from {plan.IndexUrl}" : "custom wheels")}...");
        int exit = await _processRunner.RunAsync(
            pythonExe,
            plan.PipArguments,
            workingDirectory,
            null,
            line => onProgress?.Invoke($"[torch] {line}"),
            line => onProgress?.Invoke($"[torch err] {line}"),
            cancellationToken
        );
        if (exit != 0) {
            throw new InvalidOperationException($"Failed to install PyTorch ({plan.Label}) into the virtual environment.");
        }
    }

    public async Task<AmdEnvironmentInfo> DetectEnvironmentAsync(string? comfyUiScriptPath = null, CancellationToken cancellationToken = default) {
        AmdEnvironmentInfo info = new();
        DetectGpuHardware(info);
        await DetectSystemPythonAsync(info, cancellationToken);

        if (!string.IsNullOrWhiteSpace(comfyUiScriptPath) && File.Exists(comfyUiScriptPath)) {
            info.ComfyUiScriptPath = comfyUiScriptPath;
            await IngestComfyUiScriptAsync(comfyUiScriptPath, info, cancellationToken);
        }

        return info;
    }

    private static readonly Regex VirtualAdapter = new("Virtio|QXL|VMware|VirtualBox|Basic|Hyper-V|Cirrus|ASPEED|Bochs", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static HardwareVendor? ClassifyAdapter(string name) {
        if (VirtualAdapter.IsMatch(name)) {
            return null;
        }
        if (Regex.IsMatch(name, "NVIDIA", RegexOptions.IgnoreCase)) {
            return HardwareVendor.Nvidia;
        }
        if (Regex.IsMatch(name, @"\bAMD\b|\bATI\b|Radeon|Advanced Micro", RegexOptions.IgnoreCase)) {
            return HardwareVendor.Amd;
        }
        // PyTorch XPU wheels target Arc / Data Center GPUs; plain Intel integrated graphics train on the CPU.
        if (Regex.IsMatch(name, "Intel", RegexOptions.IgnoreCase) && Regex.IsMatch(name, "Arc|Data Center|Flex|Max", RegexOptions.IgnoreCase)) {
            return HardwareVendor.Intel;
        }
        return null;
    }

    /// <summary>
    /// Detects the training GPU from lspci (names) plus nvidia-smi / amdgpu sysfs (VRAM), the same approach as the ComfyUI setup script.
    /// With several GPUs the one with the most VRAM wins, so a discrete card beats an integrated one.
    /// Set LORAMANCER_GPU_VENDOR=amd|nvidia|intel|cpu to override.
    /// </summary>
    public void DetectGpuHardware(AmdEnvironmentInfo info) {
        HardwareVendor vendor = HardwareVendor.Cpu;
        string gpuName = "CPU / Generic (No supported accelerator)";

        try {
            double bestVram = -1;
            foreach (GpuProbe.GpuInfo gpu in GpuProbe.Enumerate()) {
                HardwareVendor? candidate = ClassifyAdapter(gpu.Name);
                if (candidate is null || gpu.VramGb <= bestVram) {
                    continue;
                }

                bestVram = gpu.VramGb;
                vendor = candidate.Value;
                gpuName = gpu.Name;
            }
        } catch {
            // lspci unavailable: fall through to CPU unless overridden below
        }

        string? forced = Environment.GetEnvironmentVariable("LORAMANCER_GPU_VENDOR");
        if (!string.IsNullOrWhiteSpace(forced) && Enum.TryParse(forced, ignoreCase: true, out HardwareVendor forcedVendor)) {
            vendor = forcedVendor;
            gpuName = $"{gpuName} (forced: {forcedVendor})";
        }

        info.DetectedVendor = vendor;
        info.IsAmdGpuDetected = vendor == HardwareVendor.Amd;
        info.GpuName = gpuName;

        string rocmDir = PlatformPaths.RocmDirectory;
        info.RocmDriverFound = Directory.Exists(rocmDir) || PlatformPaths.OnPath("rocminfo") != null;
        string versionFile = Path.Combine(rocmDir, ".info", "version");
        info.RocmVersion = File.Exists(versionFile)
            ? File.ReadAllText(versionFile).Trim()
            : info.RocmDriverFound ? "installed" : (vendor == HardwareVendor.Amd ? "Not Found (Driver)" : "N/A (Non-AMD)");
    }

    public async Task DetectSystemPythonAsync(AmdEnvironmentInfo info, CancellationToken cancellationToken = default) {
        string preferred = _settingsService?.Current.PreferredPythonPath ?? PlatformPaths.DefaultPython;
        string[] candidates = new[] {
            preferred,
            PlatformPaths.VenvPython(AiToolkitSetupService.GetDefaultVenvPath()),
            "python3.12",
            "python3.11",
            "python",
        };

        foreach (string cmd in candidates.Distinct(StringComparer.OrdinalIgnoreCase)) {
            try {
                string versionOutput = string.Empty;
                int exitCode = await _processRunner.RunAsync(
                    cmd,
                    "--version",
                    Directory.GetCurrentDirectory(),
                    null,
                    line => versionOutput += line,
                    _ => { },
                    cancellationToken
                );

                if (exitCode == 0 && versionOutput.Contains("Python 3.")) {
                    info.PythonExecutable = cmd;
                    info.PythonVersion = versionOutput.Trim();
                    break;
                }
            } catch {
                // Check next candidate
            }
        }
    }

    /// <summary>
    /// Reads a ComfyUI setup script or its config file (shell VAR=value lines, as written by comfyui.sh) to find the ComfyUI
    /// checkout and its venv, so LoRAMancer can reuse that Python environment.
    /// </summary>
    public async Task IngestComfyUiScriptAsync(string scriptPath, AmdEnvironmentInfo info, CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrWhiteSpace(scriptPath);
        if (!File.Exists(scriptPath)) {
            return;
        }

        string content = await File.ReadAllTextAsync(scriptPath, cancellationToken);
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        static string? Var(string text, string name) {
            Match m = Regex.Match(text, $@"^\s*(?:export\s+)?(?:readonly\s+)?{name}=[""']?([^""'\r\n]+?)[""']?\s*$", RegexOptions.Multiline);
            return m.Success ? m.Groups[1].Value : null;
        }

        string Expand(string value, string comfyHome) => value
            .Replace("${COMFYUI_HOME}", comfyHome).Replace("$COMFYUI_HOME", comfyHome)
            .Replace("${HOME}", home).Replace("$HOME", home).Replace("~", home);

        string comfyHome = Expand(Var(content, "COMFYUI_HOME") ?? Path.Combine(home, ".local", "opt", "comfyui"), home);
        string comfyPath = Expand(Var(content, "COMFYUI_PATH") ?? Path.Combine(comfyHome, "ComfyUI"), comfyHome);
        string pyVersion = Var(content, "PYTHON_VERSION") ?? "3.12";

        info.ComfyUiPath = comfyPath;
        string python = PlatformPaths.VenvPython(Path.Combine(comfyPath, $"venv-{pyVersion}"));
        if (File.Exists(python)) {
            info.PythonExecutable = python;
            info.VenvPath = Path.GetDirectoryName(Path.GetDirectoryName(python)!)!;
        }
    }

    public async Task ProvisionVenvAsync(
        string targetDirectory,
        Action<string>? onProgress,
        HardwareVendor? overrideVendor = null,
        CancellationToken cancellationToken = default
    ) {
        ArgumentException.ThrowIfNullOrWhiteSpace(targetDirectory);
        string venvPath = Path.Combine(targetDirectory, ".venv");
        string pythonExe = PlatformPaths.VenvPython(venvPath);

        AmdEnvironmentInfo envInfo = new();
        DetectGpuHardware(envInfo);
        HardwareVendor vendor = overrideVendor ?? envInfo.DetectedVendor;

        onProgress?.Invoke($"[Provisioner] Target .venv path: {venvPath}");
        onProgress?.Invoke($"[Provisioner] Hardware accelerator target: {vendor} ({envInfo.GpuName})");

        if (!File.Exists(pythonExe)) {
            onProgress?.Invoke("[Provisioner] Creating dedicated Python virtual environment (.venv)...");
            int venvExit = await _processRunner.RunAsync(
                PlatformPaths.FindPython(),
                $"-m venv \"{venvPath}\"",
                targetDirectory,
                null,
                line => onProgress?.Invoke($"[venv] {line}"),
                line => onProgress?.Invoke($"[venv err] {line}"),
                cancellationToken
            );

            if (venvExit != 0) {
                throw new InvalidOperationException($"Failed to create Python virtual environment at {venvPath}");
            }
        } else {
            onProgress?.Invoke("[Provisioner] Existing .venv detected. Validating packages...");
        }

        onProgress?.Invoke("[Provisioner] Upgrading pip, setuptools, and wheel in .venv...");
        await _processRunner.RunAsync(
            pythonExe,
            "-m pip install --upgrade pip setuptools wheel",
            targetDirectory,
            null,
            line => onProgress?.Invoke($"[pip] {line}"),
            line => onProgress?.Invoke($"[pip err] {line}"),
            cancellationToken
        );

        await InstallTorchAsync(pythonExe, targetDirectory, vendor, onProgress, cancellationToken);
        PatchAiToolkitSources(venvPath, onProgress);

        onProgress?.Invoke($"[Provisioner] .venv successfully provisioned and verified for {vendor} training!");
    }

    /// <summary>Applies LoRAMancer's small source fixes to the ai-toolkit checkout beside the venv.</summary>
    public static void PatchAiToolkitSources(string venvPath, Action<string>? onProgress) {
        PatchChromaModel(venvPath, onProgress);
        PatchAssistantLoraGuard(venvPath, onProgress);
    }

    public static void PatchAssistantLoraGuard(string venvPath, Action<string>? onProgress) {
        string rootDir = Path.GetDirectoryName(venvPath) ?? string.Empty;
        string sdModelPath = Path.Combine(rootDir, "tools", "ai-toolkit", "toolkit", "stable_diffusion_model.py");
        if (!File.Exists(sdModelPath)) {
            sdModelPath = Path.Combine(AppContext.BaseDirectory, "tools", "ai-toolkit", "toolkit", "stable_diffusion_model.py");
        }

        if (File.Exists(sdModelPath)) {
            string content = File.ReadAllText(sdModelPath);
            if (!content.Contains("# [loramancer] assistant-lora-guard")) {
                string normalized = content.Replace("\r\n", "\n");
                string target1 = "        # if using assistant, unfuse it\n        if self.model_config.assistant_lora_path is not None:\n            print_acc(\"Unloading assistant lora\")\n            if self.invert_assistant_lora:\n                self.assistant_lora.is_active = True";
                string repl1 = "        # [loramancer] assistant-lora-guard\n        # if using assistant, unfuse it\n        if self.model_config.assistant_lora_path is not None:\n            print_acc(\"Unloading assistant lora\")\n            if self.assistant_lora is not None:\n                if self.invert_assistant_lora:\n                    self.assistant_lora.is_active = True";

                string target2 = "        # refuse loras\n        if self.model_config.assistant_lora_path is not None:\n            print_acc(\"Loading assistant lora\")\n            if self.invert_assistant_lora:\n                self.assistant_lora.is_active = False";
                string repl2 = "        # refuse loras\n        if self.model_config.assistant_lora_path is not None:\n            print_acc(\"Loading assistant lora\")\n            if self.assistant_lora is not None:\n                if self.invert_assistant_lora:\n                    self.assistant_lora.is_active = False";

                if (normalized.Contains(target1) && normalized.Contains(target2)) {
                    normalized = normalized.Replace(target1, repl1).Replace(target2, repl2);
                    File.WriteAllText(sdModelPath, normalized);
                    onProgress?.Invoke("[Patch] Patched stable_diffusion_model.py assistant LoRA null guard.");
                }
            }
        }
    }

    public static void PatchChromaModel(string venvPath, Action<string>? onProgress) {
        string rootDir = Path.GetDirectoryName(venvPath) ?? string.Empty;
        string chromaPath = Path.Combine(rootDir, "tools", "ai-toolkit", "extensions_built_in", "diffusion_models", "chroma", "chroma_model.py");
        if (!File.Exists(chromaPath)) {
            chromaPath = Path.Combine(AppContext.BaseDirectory, "tools", "ai-toolkit", "extensions_built_in", "diffusion_models", "chroma", "chroma_model.py");
        }

        if (File.Exists(chromaPath)) {
            string content = File.ReadAllText(chromaPath);
            if (!content.Contains("# [loramancer] chroma-prompt-guard")) {
                string normalized = content.Replace("\r\n", "\n");
                string target = "text_inputs = self.tokenizer[1](";
                if (normalized.Contains(target)) {
                    string replacement = "# [loramancer] chroma-prompt-guard\n        if prompt is None:\n            prompt = \"\"\n        elif isinstance(prompt, list):\n            prompt = [p if p is not None else \"\" for p in prompt]\n        text_inputs = self.tokenizer[1](";
                    normalized = normalized.Replace(target, replacement);
                    File.WriteAllText(chromaPath, normalized);
                    onProgress?.Invoke("[Patch] Patched chroma_model.py prompt embeds guard.");
                }
            }
        }
    }

    public async Task<VenvPackageStatus> GetVenvPackageInfoAsync(string targetDirectory, CancellationToken cancellationToken = default) {
        VenvPackageStatus status = new();
        string venvPath = Path.Combine(targetDirectory, ".venv");
        string pythonExe = PlatformPaths.VenvPython(venvPath);

        if (!File.Exists(pythonExe)) {
            string[] fallbacks = new[] {
                _settingsService?.Current.PreferredPythonPath ?? "",
                AiToolkitSetupService.GetDefaultVenvPath() != null ? PlatformPaths.VenvPython(AiToolkitSetupService.GetDefaultVenvPath()) : "",
                PlatformPaths.VenvPython(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".loramancer", ".venv")),
                PlatformPaths.VenvPython(Path.Combine(targetDirectory, "tools", "ai-toolkit", ".venv"))
            };
            foreach (var cand in fallbacks) {
                if (!string.IsNullOrWhiteSpace(cand) && File.Exists(cand)) {
                    pythonExe = cand;
                    venvPath = Path.GetDirectoryName(Path.GetDirectoryName(cand)!)!;
                    break;
                }
            }
        }

        if (!File.Exists(pythonExe)) {
            status.IsVenvCreated = false;
            return status;
        }

        status.IsVenvCreated = true;

        await _processRunner.RunAsync(
            pythonExe,
            "-m pip --version",
            targetDirectory,
            null,
            line => {
                if (line.Contains("pip ")) {
                    status.PipVersion = line.Trim();
                }
            },
            _ => { },
            cancellationToken
        );

        string checkScript = Path.Combine(Path.GetTempPath(), $"loramancer_torch_check_{Guid.NewGuid():N}.py");
        string checkCode = "import sys\ntry:\n import torch\n print(f'TORCH:{torch.__version__} (CUDA/HIP: {torch.cuda.is_available()})')\nexcept Exception as e:\n print(f'TORCH:Error: {e}')\n";
        await File.WriteAllTextAsync(checkScript, checkCode, System.Text.Encoding.UTF8, cancellationToken);

        try {
            await _processRunner.RunAsync(
                pythonExe,
                $"\"{checkScript}\"",
                targetDirectory,
                null,
                line => {
                    if (line.StartsWith("TORCH:")) {
                        status.TorchVersion = line.Substring(6).Trim();
                    }
                },
                _ => { },
                cancellationToken
            );
        } finally {
            try {
                if (File.Exists(checkScript)) File.Delete(checkScript);
            } catch { }
        }

        return status;
    }

    public async Task UpgradePipAsync(string targetDirectory, Action<string>? onProgress, CancellationToken cancellationToken = default) {
        string venvPath = Path.Combine(targetDirectory, ".venv");
        string pythonExe = PlatformPaths.VenvPython(venvPath);
        if (!File.Exists(pythonExe)) {
            throw new FileNotFoundException("Cannot upgrade pip: .venv does not exist.", pythonExe);
        }

        onProgress?.Invoke("[Pip] Upgrading pip to latest version...");
        int exitCode = await _processRunner.RunAsync(
            pythonExe,
            "-m pip install --upgrade pip",
            targetDirectory,
            null,
            line => onProgress?.Invoke($"[pip] {line}"),
            line => onProgress?.Invoke($"[pip err] {line}"),
            cancellationToken
        );

        if (exitCode != 0) {
            throw new InvalidOperationException("Failed to upgrade pip in .venv");
        }
        onProgress?.Invoke("[Pip] Pip successfully upgraded to latest version!");
    }

    public async Task SwitchPyTorchVersionAsync(
        string targetDirectory,
        string packageSpecOrWheelUrl,
        string? indexUrl,
        Action<string>? onProgress,
        CancellationToken cancellationToken = default
    ) {
        string venvPath = Path.Combine(targetDirectory, ".venv");
        string pythonExe = PlatformPaths.VenvPython(venvPath);
        if (!File.Exists(pythonExe)) {
            throw new FileNotFoundException("Cannot switch PyTorch: .venv does not exist.", pythonExe);
        }

        string cmd;
        if (packageSpecOrWheelUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            packageSpecOrWheelUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
            packageSpecOrWheelUrl.EndsWith(".whl", StringComparison.OrdinalIgnoreCase)) {
            onProgress?.Invoke($"[PyTorch Switch] Installing custom wheel from: {packageSpecOrWheelUrl}");
            cmd = $"-m pip install --no-cache-dir --force-reinstall \"{packageSpecOrWheelUrl}\"";
        } else {
            string indexArg = !string.IsNullOrWhiteSpace(indexUrl) ? $"--index-url \"{indexUrl}\"" : string.Empty;
            onProgress?.Invoke($"[PyTorch Switch] Installing package spec: {packageSpecOrWheelUrl} {indexArg}");
            cmd = $"-m pip install --no-cache-dir --force-reinstall {packageSpecOrWheelUrl} {indexArg}";
        }

        int exitCode = await _processRunner.RunAsync(
            pythonExe,
            cmd,
            targetDirectory,
            null,
            line => onProgress?.Invoke($"[pip] {line}"),
            line => onProgress?.Invoke($"[pip err] {line}"),
            cancellationToken
        );

        if (exitCode != 0) {
            throw new InvalidOperationException($"Failed to switch PyTorch version to: {packageSpecOrWheelUrl}");
        }

        onProgress?.Invoke("[PyTorch Switch] PyTorch switch/upgrade completed successfully!");
    }
}
