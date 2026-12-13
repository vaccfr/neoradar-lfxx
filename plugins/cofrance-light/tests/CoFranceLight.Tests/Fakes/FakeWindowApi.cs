using NeoRadar.PluginSdk.Window;

namespace CoFranceLight.Tests.Fakes;

internal sealed class FakeWindowApi : IWindowApi
{
    public FakeWindowInterface Interface { get; } = new();

    public IWindowInterface GetInterface() => Interface;
}
