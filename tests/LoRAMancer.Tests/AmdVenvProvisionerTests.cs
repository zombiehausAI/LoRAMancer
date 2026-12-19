using LoRAMancer.App.Engines;
using LoRAMancer.App.Models;
using LoRAMancer.App.Services;

namespace LoRAMancer.Tests;

public sealed class AmdVenvProvisionerTests {
    [Theory]
    [InlineData("Advanced Micro Devices, Inc. [AMD/ATI] Navi 31 [Radeon RX 7900 XT/7900 XTX]", HardwareVendor.Amd)]
    [InlineData("NVIDIA Corporation GB202 [GeForce RTX 5090]", HardwareVendor.Nvidia)]
    [InlineData("Intel Corporation DG2 [Arc A770]", HardwareVendor.Intel)]
    public void ClassifyAdapter_RecognisesSupportedGpus(string lspciName, HardwareVendor expected) {
        Assert.Equal(expected, AmdVenvProvisioner.ClassifyAdapter(lspciName));
    }

    [Theory]
    [InlineData("Intel Corporation Raptor Lake-S GT1 [UHD Graphics 770]")]
    [InlineData("Red Hat, Inc. QXL paravirtual graphic card")]
    [InlineData("VMware SVGA II Adapter")]
    public void ClassifyAdapter_IgnoresIntegratedAndVirtualAdapters(string lspciName) {
        Assert.Null(AmdVenvProvisioner.ClassifyAdapter(lspciName));
    }

    [Theory]
    [InlineData(HardwareVendor.Amd, "https://download.pytorch.org/whl/rocm7.2")]
    [InlineData(HardwareVendor.Nvidia, "https://download.pytorch.org/whl/cu128")]
    [InlineData(HardwareVendor.Intel, "https://download.pytorch.org/whl/xpu")]
    [InlineData(HardwareVendor.Cpu, "https://download.pytorch.org/whl/cpu")]
    public void GetTorchPlan_UsesOfficialPyTorchIndexForVendor(HardwareVendor vendor, string expectedIndex) {
        AmdVenvProvisioner provisioner = new(new ProcessRunner());
        AmdVenvProvisioner.TorchInstallPlan plan = provisioner.GetTorchPlan(vendor);

        Assert.Equal(expectedIndex, plan.IndexUrl);
        Assert.Contains($"--index-url {expectedIndex}", plan.PipArguments);
        Assert.Contains("torch torchvision torchaudio", plan.PipArguments);
    }

    [Fact]
    public void GetTorchPlan_CustomWheelsReplaceTheIndex() {
        string tempFile = Path.Combine(Path.GetTempPath(), $"settings_plan_{Guid.NewGuid():N}.json");
        try {
            SettingsService settings = new(null, tempFile);
            settings.Current.AmdUseCustomWheels = true;
            settings.Current.AmdCustomWheelUrls = "/data/torch.whl /data/torchvision.whl";

            AmdVenvProvisioner.TorchInstallPlan plan = new AmdVenvProvisioner(new ProcessRunner(), settings).GetTorchPlan(HardwareVendor.Amd);

            Assert.DoesNotContain("--index-url", plan.PipArguments);
            Assert.EndsWith("/data/torch.whl /data/torchvision.whl", plan.PipArguments);
        } finally {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
    }

    [Fact]
    public async Task IngestComfyUiScript_ReadsComfyUiConfigAndFindsVenv() {
        string root = Path.Combine(Path.GetTempPath(), $"comfy_ingest_{Guid.NewGuid():N}");
        string comfy = Path.Combine(root, "ComfyUI");
        string python = Path.Combine(comfy, "venv-3.12", "bin", "python");
        Directory.CreateDirectory(Path.GetDirectoryName(python)!);
        await File.WriteAllTextAsync(python, "");
        string config = Path.Combine(root, "config");
        await File.WriteAllTextAsync(config, $"COMFYUI_HOME=\"{root}\"\nPYTHON_VERSION=3.12\n#ROCM_VERSION=7.2\n");

        try {
            AmdEnvironmentInfo info = new();
            await new AmdVenvProvisioner(new ProcessRunner()).IngestComfyUiScriptAsync(config, info);

            Assert.Equal(comfy, info.ComfyUiPath);
            Assert.Equal(python, info.PythonExecutable);
            Assert.Equal(Path.Combine(comfy, "venv-3.12"), info.VenvPath);
        } finally {
            Directory.Delete(root, true);
        }
    }
}
