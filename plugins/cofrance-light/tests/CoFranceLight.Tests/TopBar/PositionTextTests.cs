using CoFranceLight.TopBar;
using NeoRadar.PluginSdk.Fsd;
using Xunit;

namespace CoFranceLight.Tests.TopBar;

public sealed class PositionTextTests
{
    [Fact]
    public void WithNoConnection_TheModeIsFree_AndTheOesAreNotArmed()
    {
        Assert.Equal("FREE", PositionText.Mode(null));
        Assert.Equal("1.  ---", PositionText.FirstLine(null));
        Assert.Equal("2.  ---", PositionText.SecondLine(null));
        Assert.False(PositionText.IsPosition(null));
    }

    [Theory]
    [InlineData("LFPG_APP", ServerType.Live, true, "APP")]
    [InlineData("LFPO_N_TWR", ServerType.Live, true, "TWR")]
    [InlineData("LFPG_APP", ServerType.Sweatbox, true, "SIM")]
    [InlineData("LFPG_APP", ServerType.Test, true, "TEST")]
    [InlineData("PF_OBS", ServerType.Live, false, "FREE")]
    public void TheMode_FollowsTheServerThenTheCallsignsRole(string callsign, ServerType server, bool atc, string mode)
    {
        Assert.Equal(mode, PositionText.Mode(BarFixtures.Connection(callsign, server, atc)));
    }

    [Fact]
    public void TheOes_ShowTheCallsignOverThePrimaryFrequency()
    {
        ConnectionInfo connection = BarFixtures.Connection("LFMN_APP", frequency: 134475);

        Assert.Equal("1.  LFMN_APP", PositionText.FirstLine(connection));
        Assert.Equal("2.  134.475", PositionText.SecondLine(connection));
        Assert.Equal("121.005", PositionText.Megahertz(121005));
    }
}
