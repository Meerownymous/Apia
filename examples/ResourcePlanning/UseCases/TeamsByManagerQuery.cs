using Apia;
using Apia.Query;
using ResourcePlanning.UseCases.Teams;

namespace ResourcePlanning.UseCases;

/// <summary>Every team of the manager.</summary>
public sealed class TeamsByManagerQuery(Guid managerId) : AggregateQueryEnvelope<Team>(recall =>
    recall.Matching<Team>(team => team.ManagerId == managerId)
);
