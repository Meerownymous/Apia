using Apia;
using Apia.Query;
using ResourcePlanning.UseCases.Teams;

namespace ResourcePlanning.UseCases;

/// <summary>Every team of a manager.</summary>
public sealed class TeamsByManagerQuery(Guid managerId) : AggregateQueryEnvelope<Team>(recall =>
    recall.Entities<Team>()
        .Matching(team => team.ManagerId == managerId)
);
