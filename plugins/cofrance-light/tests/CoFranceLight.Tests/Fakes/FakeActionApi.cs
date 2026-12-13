using System.Collections.Generic;
using NeoRadar.PluginSdk.Actions;

namespace CoFranceLight.Tests.Fakes;

internal sealed class FakeActionApi : IActionApi
{
    public List<ClientAction> Actions { get; } = [];

    public Dictionary<string, bool> Toggles { get; } = [];

    public List<string> Runs { get; } = [];

    public IReadOnlyList<ClientAction> GetActions() => Actions;

    public bool Run(string reference)
    {
        Runs.Add(reference);
        return true;
    }

    public bool? IsOn(string reference) => Toggles.TryGetValue(reference, out bool on) ? on : null;
}
