using System;
using System.Collections.Generic;
using NeoRadar.PluginSdk.Sector;

namespace CoFranceLight.Tests.Fakes;

internal sealed class FakeSectorApi : ISectorApi
{
    public IReadOnlyList<PredictedSector> GetSequence(string callsign) => Array.Empty<PredictedSector>();
}
