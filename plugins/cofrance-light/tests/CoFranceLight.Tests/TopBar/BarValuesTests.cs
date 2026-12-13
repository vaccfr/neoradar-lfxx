using System.Collections.Generic;
using CoFranceLight.TopBar;
using Xunit;

namespace CoFranceLight.Tests.TopBar;

public sealed class BarValuesTests
{
    [Fact]
    public void LowerList_StartsAtGround_ThenTheClientGridFrom005To445()
    {
        IReadOnlyList<BarChoice> choices = BarValues.LowerChoices(null);

        Assert.Equal(new BarChoice("GND", null), choices[0]);
        Assert.Equal(new BarChoice("005", 5), choices[1]);
        Assert.Equal(new BarChoice("445", 445), choices[^1]);
        Assert.Equal(46, choices.Count);
    }

    [Fact]
    public void UpperList_EndsUnlimited()
    {
        IReadOnlyList<BarChoice> choices = BarValues.UpperChoices(245);

        Assert.Equal(new BarChoice("005", 5), choices[0]);
        Assert.Equal(new BarChoice("UNL", null), choices[^1]);
        Assert.Equal(1, Count(choices, 245));
    }

    [Fact]
    public void AValueOffTheGrid_IsListedInItsPlace()
    {
        IReadOnlyList<BarChoice> choices = BarValues.LowerChoices(100);

        int at = BarValues.IndexOf(choices, 100);
        Assert.Equal("100", choices[at].Label);
        Assert.Equal(95, choices[at - 1].Value);
        Assert.Equal(105, choices[at + 1].Value);
    }

    [Fact]
    public void TransitionAltitudes_AreFlightLevelsFrom010To250_InFeet()
    {
        IReadOnlyList<BarChoice> choices = BarValues.TransitionChoices(5000);

        Assert.Equal(new BarChoice("010", 1000), choices[0]);
        Assert.Equal(new BarChoice("050", 5000), choices[BarValues.IndexOf(choices, 5000)]);
        Assert.Equal(new BarChoice("250", 25000), choices[^1]);
    }

    [Fact]
    public void SpeedVectors_RunFrom0To30_AndKeepALongerCurrentOne()
    {
        IReadOnlyList<BarChoice> choices = BarValues.SpeedVectorChoices(45);

        Assert.Equal(new BarChoice("0", 0), choices[0]);
        Assert.Equal(new BarChoice("45", 45), choices[^1]);
    }

    [Fact]
    public void Step_MovesOneRow_AndStopsAtEitherEnd()
    {
        IReadOnlyList<BarChoice> upper = BarValues.UpperChoices(445);

        Assert.Equal(new BarChoice("UNL", null), BarValues.Step(upper, 445, +1));
        Assert.Equal(new BarChoice("435", 435), BarValues.Step(upper, 445, -1));
        Assert.Null(BarValues.Step(upper, null, +1));
        Assert.Null(BarValues.Step(BarValues.LowerChoices(null), null, -1));
    }

    [Theory]
    [InlineData(null, "GND", "UNL")]
    [InlineData(5, "005", "005")]
    [InlineData(225, "225", "225")]
    public void TheLevelFilter_IsWrittenAs4FlightWritesIt(int? level, string lower, string upper)
    {
        Assert.Equal(lower, BarValues.FilterText(level, upper: false));
        Assert.Equal(upper, BarValues.FilterText(level, upper: true));
    }

    private static int Count(IReadOnlyList<BarChoice> choices, int value)
    {
        int count = 0;
        foreach (BarChoice choice in choices)
        {
            if (choice.Value == value) count++;
        }

        return count;
    }
}
