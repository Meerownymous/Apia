using Apia;
using Apia.Query;
using ResourcePlanning.UseCases.Teams;

namespace ResourcePlanning.UseCases;

/// <summary>A query for every team of the given manager.</summary>
public sealed class TeamsByManagerQuery(Guid managerId) : AggregateQueryEnvelope<Team>(recall =>
    recall.Entities<Team>()
        .Matching(team => team.ManagerId == managerId)
);
