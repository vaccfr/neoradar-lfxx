using CoFranceLight.Tests.Fakes;
using NeoRadar.PluginSdk;
using NeoRadar.PluginSdk.Display;
using NeoRadar.PluginSdk.Logger;
using Xunit;

namespace CoFranceLight.Tests;

public sealed class CoFranceLightPluginTests
{
    private static readonly ClientInformation s_client = new("Test", "0.5.0", @"C:\NeoRadar");

    [Fact]
    public void TheManifest_NamesThePlugin_OnThisSdkMajor()
    {
        CoFranceLightPlugin plugin = new();

        Assert.Equal("CoFrance Light", plugin.Manifest.Name);
        Assert.Equal(PluginSdkVersion.Major, plugin.Manifest.SdkMajorVersion);
    }

    [Fact]
    public void ALoad_AndAnUnload_LeaveNothingBehind_AndLogNoProblem()
    {
        FakeCoreApi core = new();
        CoFranceLightPlugin plugin = new();

        plugin.Initialize(plugin.Manifest, core, s_client);
        plugin.OnDisplaySettingsChanged(new DisplaySettingsChangedEvent(null));
        Assert.Single(core.RenderingFake.Interface.Screens);
        plugin.Shutdown();

        Assert.Empty(core.RenderingFake.Interface.Screens);
        Assert.Empty(core.MenuFake.Items);
        Assert.DoesNotContain(core.LoggerFake.Lines, l => l.Level <= LogLevel.Warning);
    }

    [Fact]
    public void AnEventAfterShutdown_IsIgnored()
    {
        FakeCoreApi core = new();
        CoFranceLightPlugin plugin = new();
        plugin.Initialize(plugin.Manifest, core, s_client);
        plugin.Shutdown();

        plugin.OnTimer(new NeoRadar.PluginSdk.Timer.TimerEvent(1));

        Assert.Empty(core.LoggerFake.Lines);
    }
}
