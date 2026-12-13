using System;
using System.Globalization;
using NeoRadar.PluginSdk.Fsd;

namespace CoFranceLight.TopBar;

/// <summary>The CWP mode word and the OEs lines of the Global Menu, from the user's network connection.</summary>
internal static class PositionText
{
    public const string Free = "FREE";
    public const string Simulator = "SIM";
    public const string Test = "TEST";
    public const string NotArmed = "---";

    /// <summary>
    /// SIM on a sweatbox, TEST on a test server, the position's role from its callsign (APP, TWR) on the live network,
    /// and FREE when no controller position is open.
    /// </summary>
    public static string Mode(ConnectionInfo? connection)
    {
        if (connection is not { IsConnected: true }) return Free;
        if (connection.ServerType == ServerType.Sweatbox) return Simulator;
        if (connection.ServerType == ServerType.Test) return Test;
        if (!IsPosition(connection)) return Free;

        int underscore = connection.Callsign.LastIndexOf('_');
        string role = underscore >= 0 ? connection.Callsign[(underscore + 1)..] : string.Empty;
        return role.Length is > 0 and <= 4 ? role.ToUpperInvariant() : connection.Facility.ToString();
    }

    public static bool IsPosition(ConnectionInfo? connection) =>
        connection is { IsConnected: true, IsATC: true } && connection.Facility != NetworkFacility.OBS;

    /// <summary>The OEs field's first line: the callsign, or --- while no position is open.</summary>
    public static string FirstLine(ConnectionInfo? connection) =>
        "1.  " + (connection is { IsConnected: true } && connection.Callsign.Length > 0 ? connection.Callsign : NotArmed);

    /// <summary>The second line: the primary frequency in MHz, or ---.</summary>
    public static string SecondLine(ConnectionInfo? connection) =>
        "2.  " + (connection is { IsConnected: true } && connection.Frequencies.Count > 0 ? Megahertz(connection.Frequencies[0]) : NotArmed);

    public static string Megahertz(int kilohertz) =>
        (kilohertz / 1000).ToString(CultureInfo.InvariantCulture) + "." + Math.Abs(kilohertz % 1000).ToString("D3", CultureInfo.InvariantCulture);
}
