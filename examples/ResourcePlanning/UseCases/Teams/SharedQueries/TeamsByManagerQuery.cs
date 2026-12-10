using Apia;
using Apia.Query;

namespace ResourcePlanning.UseCases.Teams.SharedQueries;

/// <summary>Every team of the manager.</summary>
public sealed class TeamsByManagerQuery(Guid managerId) : AggregateQueryEnvelope<Team>(recall =>
    recall.Matching<Team>(team => team.ManagerId == managerId)
);
