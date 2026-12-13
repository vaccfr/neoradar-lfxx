using System;
using System.Collections.Generic;
using NeoRadar.PluginSdk.Coordination;

namespace CoFranceLight.TopBar;

/// <summary>
/// Counts the coordination proposals that wait for the user's answer: the flights named by the proposals the user
/// received, each read again on a count, so an answer, a withdrawal or a lapse drops out without an event of its own.
/// </summary>
internal sealed class CoordinationWatch
{
    private readonly ICoordinationApi _coordination;
    private readonly HashSet<string> _flights = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _gate = new();

    public CoordinationWatch(ICoordinationApi coordination)
    {
        _coordination = coordination;
    }

    public void Received(CoordinationProposal proposal)
    {
        if (proposal.Callsign.Length == 0) return;

        lock (_gate)
        {
            _flights.Add(proposal.Callsign);
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            _flights.Clear();
        }
    }

    /// <summary>The proposals still open that <paramref name="ownCallsign"/> did not make; a flight with none is forgotten.</summary>
    public int Count(string? ownCallsign)
    {
        lock (_gate)
        {
            int pending = 0;
            List<string> settled = [];
            foreach (string flight in _flights)
            {
                int open = 0;
                foreach (CoordinationProposal proposal in _coordination.GetProposals(flight))
                {
                    bool mine = ownCallsign is not null && string.Equals(proposal.ProposedBy, ownCallsign, StringComparison.OrdinalIgnoreCase);
                    if (proposal.Status == CoordinationProposalStatus.Proposed && !mine) open++;
                }

                if (open == 0) settled.Add(flight);
                pending += open;
            }

            foreach (string flight in settled)
            {
                _flights.Remove(flight);
            }

            return pending;
        }
    }
}
