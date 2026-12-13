using System;
using System.Collections.Generic;
using System.Globalization;
using NeoRadar.PluginSdk.Display;

namespace CoFranceLight.TopBar;

/// <summary>One row of a value list: its label and the value a click sets, null for ground or unlimited, or the unit it sets.</summary>
internal readonly record struct BarChoice(string Label, int? Value, SpeedVectorUnit? Unit = null);

/// <summary>The value grids the client's own title bar offers, and how each value is written.</summary>
internal static class BarValues
{
    // Levels are in hundreds of feet, every 1,000 ft from 500, as the client's grid.
    public const int LowestLevel = 5;
    public const int HighestLevel = 445;
    public const int LevelStep = 10;

    // Transition altitudes in feet, FL010 to FL250 in 500 ft steps.
    public const int LowestTransitionAltitude = 1000;
    public const int HighestTransitionAltitude = 25000;
    public const int TransitionAltitudeStep = 500;

    public const int LongestListedSpeedVector = 30;
    public const int LongestSpeedVector = 99;

    /// <summary>A level filter bound as the Global Menu writes it: three digits, GND or UNL.</summary>
    public static string FilterText(int? level, bool upper) => level is int l ? Hundreds(l) : upper ? "UNL" : "GND";

    public static string TransitionText(int feet) => Hundreds(feet / 100);

    public static string UnitText(SpeedVectorUnit unit) => unit == SpeedVectorUnit.Minutes ? "MIN" : "NM";

    public static string SpeedVectorText(int length) => length.ToString(CultureInfo.InvariantCulture);

    /// <summary>Ground, then every level up the grid, with <paramref name="current"/> in its place when the grid lacks it.</summary>
    public static IReadOnlyList<BarChoice> LowerChoices(int? current)
    {
        List<BarChoice> choices = [new BarChoice(FilterText(null, upper: false), null)];
        choices.AddRange(Levels(current, l => FilterText(l, upper: false)));
        return choices;
    }

    /// <summary>Every level up the grid, then unlimited, with <paramref name="current"/> in its place when the grid lacks it.</summary>
    public static IReadOnlyList<BarChoice> UpperChoices(int? current)
    {
        List<BarChoice> choices = Levels(current, l => FilterText(l, upper: true));
        choices.Add(new BarChoice(FilterText(null, upper: true), null));
        return choices;
    }

    public static IReadOnlyList<BarChoice> TransitionChoices(int currentFeet)
    {
        List<BarChoice> choices = [];
        for (int feet = LowestTransitionAltitude; feet <= HighestTransitionAltitude; feet += TransitionAltitudeStep)
        {
            choices.Add(new BarChoice(TransitionText(feet), feet));
        }

        return WithValue(choices, currentFeet, TransitionText);
    }

    public static IReadOnlyList<BarChoice> SpeedVectorChoices(int currentLength)
    {
        List<BarChoice> choices = [];
        for (int length = 0; length <= LongestListedSpeedVector; length++)
        {
            choices.Add(new BarChoice(SpeedVectorText(length), length));
        }

        return WithValue(choices, currentLength, SpeedVectorText);
    }

    /// <summary>The index of the row that sets <paramref name="value"/>, or -1.</summary>
    public static int IndexOf(IReadOnlyList<BarChoice> choices, int? value)
    {
        for (int i = 0; i < choices.Count; i++)
        {
            if (choices[i].Value == value) return i;
        }

        return -1;
    }

    /// <summary>The row <paramref name="direction"/> steps from the current value (+1 down the list), or null at either end.</summary>
    public static BarChoice? Step(IReadOnlyList<BarChoice> choices, int? current, int direction)
    {
        int at = IndexOf(choices, current);
        if (at < 0 || direction == 0) return null;

        int next = at + Math.Sign(direction);
        return next >= 0 && next < choices.Count ? choices[next] : null;
    }

    private static List<BarChoice> Levels(int? current, Func<int?, string> text)
    {
        List<BarChoice> levels = [];
        for (int level = LowestLevel; level <= HighestLevel; level += LevelStep)
        {
            levels.Add(new BarChoice(text(level), level));
        }

        return current is int value ? WithValue(levels, value, l => text(l)) : levels;
    }

    private static List<BarChoice> WithValue(List<BarChoice> grid, int value, Func<int, string> text)
    {
        if (IndexOf(grid, value) >= 0) return grid;

        int at = grid.FindIndex(c => c.Value is int v && v > value);
        grid.Insert(at < 0 ? grid.Count : at, new BarChoice(text(value), value));
        return grid;
    }

    private static string Hundreds(int value) => value.ToString("D3", CultureInfo.InvariantCulture);
}
