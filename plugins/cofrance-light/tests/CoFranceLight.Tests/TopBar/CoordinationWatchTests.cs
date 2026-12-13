using System.Collections.Generic;
using CoFranceLight.Tests.Fakes;
using CoFranceLight.TopBar;
using NeoRadar.PluginSdk.Coordination;
using Xunit;

namespace CoFranceLight.Tests.TopBar;

public sealed class CoordinationWatchTests
{
    private readonly FakeCoordinationApi _api = new();
    private readonly CoordinationWatch _watch;

    public CoordinationWatchTests()
    {
        _watch = new CoordinationWatch(_api);
    }

    [Fact]
    public void AReceivedProposal_CountsWhileItWaits_AndNotOnceAnswered()
    {
        CoordinationProposal proposal = Proposal("AFR123", "1", "LFFF_N_CTR");
        _api.Proposals["AFR123"] = [proposal];

        _watch.Received(proposal);
        Assert.Equal(1, _watch.Count("LFPG_APP"));

        _api.Proposals["AFR123"] = [proposal with { Status = CoordinationProposalStatus.Accepted }];
        Assert.Equal(0, _watch.Count("LFPG_APP"));
    }

    [Fact]
    public void TheUsersOwnProposals_AreNotCounted()
    {
        CoordinationProposal mine = Proposal("EZY45", "2", "LFPG_APP");
        _api.Proposals["EZY45"] = [mine, Proposal("EZY45", "3", "LFFF_CTR")];

        _watch.Received(mine);

        Assert.Equal(1, _watch.Count("lfpg_app"));
    }

    [Fact]
    public void AFlightWithNothingOpen_IsForgotten_AndReadNoMore()
    {
        _watch.Received(Proposal("BAW1", "4", "LFFF_CTR"));
        _watch.Count(null);
        int reads = _api.Reads;

        _watch.Count(null);

        Assert.Equal(reads, _api.Reads);
    }

    [Fact]
    public void Clear_ForgetsEveryFlight()
    {
        CoordinationProposal proposal = Proposal("AFR9", "5", "LFFF_CTR");
        _api.Proposals["AFR9"] = new List<CoordinationProposal> { proposal };
        _watch.Received(proposal);

        _watch.Clear();

        Assert.Equal(0, _watch.Count(null));
    }

    private static CoordinationProposal Proposal(string callsign, string id, string by) => new()
    {
        Callsign = callsign,
        ProposalIdentifier = id,
        ProposedBy = by,
        Status = CoordinationProposalStatus.Proposed,
    };
}
