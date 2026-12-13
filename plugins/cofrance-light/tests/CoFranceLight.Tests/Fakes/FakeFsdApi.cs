using NeoRadar.PluginSdk.Fsd;

namespace CoFranceLight.Tests.Fakes;

internal sealed class FakeFsdApi : IFsdApi
{
    public ConnectionInfo? Connection { get; set; }

    public ConnectionInfo? GetConnection() => Connection;
}
