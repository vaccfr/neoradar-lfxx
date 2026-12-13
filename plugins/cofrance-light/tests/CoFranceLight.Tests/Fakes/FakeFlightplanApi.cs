using System.Collections.Generic;
using NeoRadar.PluginSdk.Airport;
using NeoRadar.PluginSdk.Flightplan;

namespace CoFranceLight.Tests.Fakes;

internal sealed class FakeFlightplanApi : IFlightplanApi
{
    public List<Flightplan> All { get; } = new();

    public List<RunwayOption> Runways { get; } = new();

    public List<ProcedureOption> Procedures { get; } = new();

    public List<(string Callsign, RunwayType Type, string Runway)> RunwaysAssigned { get; } = new();

    public List<(string Callsign, ProcedureType Type, string Procedure, string Runway)> ProceduresAssigned { get; } = new();

    public IReadOnlyList<Flightplan> GetAll() => All.ToArray();

    public Flightplan? GetByCallsign(string callsign) => All.Find(f => f.Callsign == callsign);

    public IReadOnlyList<RunwayOption> GetRunwayOptions(string callsign, RunwayType type) => Runways.ToArray();

    public IReadOnlyList<ProcedureOption> GetProcedureOptions(string callsign, ProcedureType type, string runway) => Procedures.ToArray();

    public bool AssignRunway(string callsign, RunwayType type, string runway)
    {
        RunwaysAssigned.Add((callsign, type, runway));
        return true;
    }

    public bool AssignProcedure(string callsign, ProcedureType type, string procedure, string runway)
    {
        ProceduresAssigned.Add((callsign, type, procedure, runway));
        return true;
    }

    public List<(string Callsign, FlightplanFields Fields)> Sent { get; } = new();

    public bool Send(string callsign, FlightplanFields fields)
    {
        Sent.Add((callsign, fields));
        return true;
    }
}
