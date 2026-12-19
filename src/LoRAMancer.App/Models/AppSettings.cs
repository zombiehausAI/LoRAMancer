namespace LoRAMancer.App.Models;

public sealed class AppSettings {
    // The GPU vendor is detected with lspci (see GpuProbe) and the matching official PyTorch wheel index is used.
    // Indexes: https://download.pytorch.org/whl/<rocmX.Y | cuXXX | xpu | cpu>

    // AMD ROCm Configuration (Default: Official PyTorch ROCm index)
    public const string DefaultRocmVersion = "7.2";
    public string AmdIndexUrl { get; set; } = $"https://download.pytorch.org/whl/rocm{DefaultRocmVersion}";
    public string AmdPackageSpec { get; set; } = "torch torchvision torchaudio";
    public bool AmdUseCustomWheels { get; set; } = false;
    public string AmdCustomWheelUrls { get; set; } = string.Empty;

    // Last PyTorch version string seen in the venv (informational, reported to remote clients)
    public string PyTorchVersion { get; set; } = string.Empty;

    // NVIDIA CUDA Configuration (Default: Official PyTorch CUDA 12.8 index, required by Blackwell GPUs)
    public string NvidiaIndexUrl { get; set; } = "https://download.pytorch.org/whl/cu128";
    public string NvidiaPackageSpec { get; set; } = "torch torchvision torchaudio";
    public bool NvidiaUseCustomWheels { get; set; } = false;
    public string NvidiaCustomWheelUrls { get; set; } = string.Empty;

    // Intel Arc / XPU Configuration (Default: Official PyTorch XPU index)
    public string IntelIndexUrl { get; set; } = "https://download.pytorch.org/whl/xpu";
    public string IntelPackageSpec { get; set; } = "torch torchvision torchaudio";
    public bool IntelUseCustomWheels { get; set; } = false;
    public string IntelCustomWheelUrls { get; set; } = string.Empty;

    // CPU Fallback Configuration
    public string CpuIndexUrl { get; set; } = "https://download.pytorch.org/whl/cpu";
    public string CpuPackageSpec { get; set; } = "torch torchvision torchaudio";

    public string PreferredPythonPath { get; set; } = LoRAMancer.App.Services.PlatformPaths.DefaultPython;
    public string DefaultOutputDirectory { get; set; } = string.Empty;
    public string LoraStorageDirectory { get; set; } = string.Empty;
    public string LastSubfolderPath { get; set; } = string.Empty;
    public string LastActiveLibraryId { get; set; } = string.Empty;
    public string UpdateManifestUrl { get; set; } = "https://raw.githubusercontent.com/zombiehausAI/LoRAMancer/main/VERSION";
    public bool AutoCheckUpdatesOnStartup { get; set; } = true;
    public string StartupSection {
        get => string.IsNullOrWhiteSpace(_startupSection) ? "vault" : _startupSection;
        set => _startupSection = string.IsNullOrWhiteSpace(value) ? "vault" : value;
    }
    private string _startupSection = "vault";
    public bool EnableDarkTheme { get; set; } = true;
    public string ThemePreset { get; set; } = "dark-purple";
    public string? CustomPrimaryColor { get; set; }
    public bool MinimizeToTrayOnClose { get; set; } = true;

    // Post-Forge Showcase Gallery Configuration
    public List<string> ShowcaseDirectories { get; set; } = new();
    public List<string> ShowcaseCustomTags { get; set; } = new() { "Favorites", "Best Likeness", "Experimental", "Overbaked", "Keeper" };
    public List<string> ShowcaseCustomCategories { get; set; } = new() { "Portraits", "Styles", "Landscapes", "Characters", "Objects", "Concepts" };
    public string ShowcaseDefaultSort { get; set; } = "newest";
    public Dictionary<string, string> ShowcaseFolderSortOrders { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    // Saved Prompts Directory (Default: ~/.loramancer/saved_prompts or custom path)
    public string SavedPromptsDirectory { get; set; } = string.Empty;

    // Image Harvester Multi-Provider Configuration
    public bool HarvestSearchAllProviders { get; set; } = false;
    public string HarvestLastSelectedProvider { get; set; } = "duckduckgo";
    public List<string> HarvestDisabledProviderIds { get; set; } = new();
    public List<HarvestProviderDefinition> HarvestCustomProviders { get; set; } = new();

    // Studio Database & PostgreSQL Configuration
    public string DatabaseProvider { get; set; } = "SQLite"; // "SQLite" or "PostgreSQL"
    public string PgHost { get; set; } = "localhost";
    public int PgPort { get; set; } = 5432;
    public string PgDatabase { get; set; } = "loramancer_studio";
    public string PgUsername { get; set; } = "postgres";
    public string PgPassword { get; set; } = string.Empty;
    public string PgSslMode { get; set; } = "Prefer";

    // AI-Toolkit & Training Environment
    public string AiToolkitRepoUrl { get; set; } = "https://github.com/ostris/ai-toolkit.git";
    public string AiToolkitPath { get; set; } = string.Empty;
    public string AiToolkitBranch { get; set; } = "main";
    public string HfHomeCachePath { get; set; } = string.Empty;

    // User Profile & Identifiable Information
    public string UserEmail { get; set; } = string.Empty;
    public string UserDisplayName { get; set; } = string.Empty;

    // API Keys & Integrations
    public string HuggingFaceToken { get; set; } = string.Empty;
    public string CivitaiApiKey { get; set; } = string.Empty;
    public string OllamaEndpointUrl { get; set; } = "http://localhost:11434";
    public string OllamaApiKey { get; set; } = string.Empty;
    public string OllamaDefaultModel { get; set; } = "llama3.2-vision";
    public List<string> OllamaDiscoveredModels { get; set; } = new();

    // ComfyUI Integration (Local, LAN, or WAN)
    public string ComfyUiEndpointUrl { get; set; } = "http://127.0.0.1:8188";
    public string ComfyUiLorasDirectory { get; set; } = string.Empty;
    public string ComfyUiCustomWorkflowJson { get; set; } = string.Empty;
    public bool ComfyUiAutoDeployLora { get; set; } = true;

    // Network Server / Remote Engine
    public bool ServerEnabled { get; set; }
    public bool AutoStartServerOnAppLaunch { get; set; } = false;
    public int ServerPort { get; set; } = 8420;
    public string ServerBindAddress { get; set; } = "0.0.0.0";
    public string ServerAccessToken { get; set; } = string.Empty;
    public bool RequireAuthForWebAccess { get; set; } = true;
    public string RemoteUploadsDirectory { get; set; } = string.Empty;

    // Public Internet Sharing & Tunneling
    public bool EnablePublicInternetTunnel { get; set; }
    public string PublicCustomDomainUrl { get; set; } = string.Empty;
    public string PublicTunnelType { get; set; } = "cloudflare"; // cloudflare, custom

    // Remote Client Node Connection
    public bool ClientRemoteMode { get; set; }
    public string ClientRemoteHostUrl { get; set; } = "http://localhost:8420";
    public string ClientRemoteAccessToken { get; set; } = string.Empty;

    public void ResetAmdToDefault() {
        AmdIndexUrl = $"https://download.pytorch.org/whl/rocm{DefaultRocmVersion}";
        AmdPackageSpec = "torch torchvision torchaudio";
        AmdUseCustomWheels = false;
        AmdCustomWheelUrls = string.Empty;
    }

    public void ResetNvidiaToDefault() {
        NvidiaIndexUrl = "https://download.pytorch.org/whl/cu128";
        NvidiaPackageSpec = "torch torchvision torchaudio";
        NvidiaUseCustomWheels = false;
        NvidiaCustomWheelUrls = string.Empty;
    }

    public void ResetIntelToDefault() {
        IntelIndexUrl = "https://download.pytorch.org/whl/xpu";
        IntelPackageSpec = "torch torchvision torchaudio";
        IntelUseCustomWheels = false;
        IntelCustomWheelUrls = string.Empty;
    }

    public void ResetCpuToDefault() {
        CpuIndexUrl = "https://download.pytorch.org/whl/cpu";
        CpuPackageSpec = "torch torchvision torchaudio";
    }
}
