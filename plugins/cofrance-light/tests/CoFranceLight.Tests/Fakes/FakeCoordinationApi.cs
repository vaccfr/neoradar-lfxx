using System;
using System.Collections.Generic;
using NeoRadar.PluginSdk.Coordination;

namespace CoFranceLight.Tests.Fakes;

internal sealed class FakeCoordinationApi : ICoordinationApi
{
    public Dictionary<string, List<CoordinationProposal>> Proposals { get; } = new(StringComparer.OrdinalIgnoreCase);

    public int Reads { get; private set; }

    public CoordinationSummary? GetSummary(string callsign) => null;

    public IReadOnlyList<CoordinationProposal> GetProposals(string callsign)
    {
        Reads++;
        return Proposals.TryGetValue(callsign, out List<CoordinationProposal>? proposals) ? proposals : Array.Empty<CoordinationProposal>();
    }

    public bool ProposeLevel(string callsign, string peer, CoordinationBoundary boundary, int levelFeet) => false;

    public bool ProposePoint(string callsign, string peer, CoordinationBoundary boundary, string fix) => false;

    public bool ProposeNextController(string callsign, string nextController) => false;

    public bool Respond(string proposalIdentifier, bool accept, int? counterLevelFeet = null, string? counterFix = null) => false;

    public bool Withdraw(string proposalIdentifier) => false;
}
