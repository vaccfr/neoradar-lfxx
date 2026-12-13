using NeoRadar.PluginSdk.Rendering;

namespace CoFranceLight.Tests.Fakes;

internal sealed class FakeRenderingApi : IRenderingApi
{
    public FakeRenderingInterface Interface { get; } = new();

    public IRenderingInterface GetInterface() => Interface;
}
