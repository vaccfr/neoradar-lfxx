using System;
using System.Collections.Generic;
using NeoRadar.PluginSdk.Trajectory;

namespace CoFranceLight.Tests.Fakes;

internal sealed class FakeTrajectoryApi : ITrajectoryApi
{
    public HashSet<string> Interests { get; } = new();

    public Trajectory? GetTrajectory(string callsign, TrajectoryProduct product) => null;

    public IReadOnlyList<RouteEta> GetRouteEtas(string callsign) => Array.Empty<RouteEta>();

    public bool RequestInterest(string callsign)
    {
        Interests.Add(callsign);
        return true;
    }

    public bool ReleaseInterest(string callsign) => Interests.Remove(callsign);
}
