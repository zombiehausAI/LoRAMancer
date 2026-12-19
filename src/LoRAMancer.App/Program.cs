using LoRAMancer.App.Components;
using LoRAMancer.App.Engines;
using LoRAMancer.App.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using Photino.Blazor;

namespace LoRAMancer.App;

public static class Program {
    [STAThread]
    public static void Main(string[] args) {
        PhotinoBlazorAppBuilder appBuilder = PhotinoBlazorAppBuilder.CreateDefault(args);

        appBuilder.Services.AddMudServices();
        appBuilder.Services.AddLogging();

        appBuilder.Services.AddSingleton<HttpClient>();
        appBuilder.Services.AddSingleton<ProcessRunner>();
        appBuilder.Services.AddSingleton<ModelArchitectureRegistry>();
        appBuilder.Services.AddSingleton<SettingsService>();
        appBuilder.Services.AddSingleton<ThemeService>();
        appBuilder.Services.AddSingleton<AuthTokenManagerService>();
        appBuilder.Services.AddSingleton<AiToolkitSetupService>();
        appBuilder.Services.AddSingleton<CivitaiService>();
        appBuilder.Services.AddSingleton<HuggingFaceService>();
        appBuilder.Services.AddSingleton<DanbooruTagService>();
        appBuilder.Services.AddSingleton<LoraMetadataAggregatorService>();
        appBuilder.Services.AddSingleton<SafeTensorsMetadataReader>();
        appBuilder.Services.AddSingleton<AiToolkitConfigBuilder>();
        appBuilder.Services.AddSingleton<AmdVenvProvisioner>();
        appBuilder.Services.AddSingleton<TrainingRunnerService>();
        appBuilder.Services.AddSingleton<TrainingEstimationService>();
        appBuilder.Services.AddSingleton<DatasetInspectorService>();
        appBuilder.Services.AddSingleton<NativeFileDialogService>();
        appBuilder.Services.AddSingleton<PluginManagerService>();
        appBuilder.Services.AddSingleton<AutoUpdateService>();
        appBuilder.Services.AddSingleton<PublicTunnelService>();
        appBuilder.Services.AddSingleton<NetworkServerService>();
        appBuilder.Services.AddSingleton<RemoteTrainingClientService>();
        appBuilder.Services.AddSingleton<LoraHistoryService>();
        appBuilder.Services.AddSingleton<LoraDatabaseService>();
        appBuilder.Services.AddSingleton<LoraLibraryService>();
        appBuilder.Services.AddSingleton<LoraUpdaterService>();
        appBuilder.Services.AddSingleton<ComfyUiService>();
        appBuilder.Services.AddSingleton<DatasetCuratorService>();
        appBuilder.Services.AddSingleton<LoraSurgeryService>();
        appBuilder.Services.AddSingleton<LoraDiffService>();
        appBuilder.Services.AddSingleton<SemanticCollisionService>();
        appBuilder.Services.AddSingleton<LoraBenchmarkService>();
        appBuilder.Services.AddSingleton<OverbakeRadarService>();
        appBuilder.Services.AddSingleton<LoraEchoHunterService>();
        appBuilder.Services.AddSingleton<LoraDeAnonymizerService>();
        appBuilder.Services.AddSingleton<LoraChopShopService>();
        appBuilder.Services.AddSingleton<StudioSessionService>();
        appBuilder.Services.AddSingleton<PostForgeShowcaseService>();
        appBuilder.Services.AddSingleton<ShowcaseThumbnailService>();
        appBuilder.Services.AddSingleton<ZombiehausPromptService>();
        appBuilder.Services.AddSingleton<TrainingRecipeService>();
        appBuilder.Services.AddSingleton<ImageHarvesterService>();
        appBuilder.Services.AddSingleton<SystemTrayService>();
        appBuilder.Services.AddSingleton<ClipboardService>();

        appBuilder.RootComponents.Add<Routes>("#app");

        PhotinoBlazorApp app = appBuilder.Build();

        string iconPath = Path.Combine(AppContext.BaseDirectory, "Resources", "AppIcon", "appicon.png");
        app.MainWindow
            .SetTitle("LoRAMancer")
            .SetSize(1500, 950)
            .SetUseOsDefaultSize(false)
            .SetResizable(true);
        if (File.Exists(iconPath)) {
            app.MainWindow.SetIconFile(iconPath);
        }

        app.Services.GetRequiredService<SystemTrayService>().Initialize(app);

        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            Console.Error.WriteLine($"Fatal: {e.ExceptionObject}");

        app.Run();
    }
}
