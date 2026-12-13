using System.Collections.Generic;
using NeoRadar.PluginSdk.Display;

namespace CoFranceLight.Tests.Fakes;

internal sealed class FakeDisplayApi : IDisplayApi
{
    public DisplaySettings? Settings { get; set; }

    public List<OpenProfile> OpenProfiles { get; } = [];

    public List<string> Calls { get; } = [];

    public DisplaySettings? GetSettings() => Settings;

    public IReadOnlyList<OpenProfile> GetOpenProfiles() => OpenProfiles;

    public bool SetSpeedVector(SpeedVectorUnit unit, int length) => Record($"SetSpeedVector {unit} {length}");

    public bool SetLowerLevel(int? level) => Record($"SetLowerLevel {level}");

    public bool SetUpperLevel(int? level) => Record($"SetUpperLevel {level}");

    public bool SetTransitionAltitude(int feet) => Record($"SetTransitionAltitude {feet}");

    public bool SetFilter(TrafficFilter filter, bool shown) => Record($"SetFilter {filter} {shown}");

    public bool SelectProfile(string name) => Record($"SelectProfile {name}");

    private bool Record(string call)
    {
        Calls.Add(call);
        return Settings is not null;
    }
}
