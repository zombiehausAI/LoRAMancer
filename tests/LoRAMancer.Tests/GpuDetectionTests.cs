using LoRAMancer.App.Engines;
using LoRAMancer.App.Models;
using LoRAMancer.App.Services;
using Xunit.Abstractions;

namespace LoRAMancer.Tests;

public sealed class GpuDetectionTests(ITestOutputHelper output) {
    [Fact]
    public void DetectGpuHardware_ReturnsAKnownVendorOnAnyMachine() {
        AmdEnvironmentInfo info = new();
        new AmdVenvProvisioner(new ProcessRunner()).DetectGpuHardware(info);

        output.WriteLine($"vendor={info.DetectedVendor} gpu='{info.GpuName}' rocm={info.RocmDriverFound}/{info.RocmVersion}");
        Assert.True(Enum.IsDefined(info.DetectedVendor));
        Assert.False(string.IsNullOrWhiteSpace(info.GpuName));
        Assert.Equal(info.DetectedVendor == HardwareVendor.Amd, info.IsAmdGpuDetected);
    }

    [Fact]
    public void DetectGpuHardware_HonoursVendorOverride() {
        string? previous = Environment.GetEnvironmentVariable("LORAMANCER_GPU_VENDOR");
        try {
            Environment.SetEnvironmentVariable("LORAMANCER_GPU_VENDOR", "nvidia");
            AmdEnvironmentInfo info = new();
            new AmdVenvProvisioner(new ProcessRunner()).DetectGpuHardware(info);
            Assert.Equal(HardwareVendor.Nvidia, info.DetectedVendor);
        } finally {
            Environment.SetEnvironmentVariable("LORAMANCER_GPU_VENDOR", previous);
        }
    }

    [Fact]
    public void GpuProbe_Enumerate_NeverThrows() {
        foreach (GpuProbe.GpuInfo gpu in GpuProbe.Enumerate()) {
            output.WriteLine($"{gpu.Name} vram={gpu.VramGb:F1} GB");
            Assert.False(string.IsNullOrWhiteSpace(gpu.Name));
        }
    }
}
