using System.Linq.Expressions;
using Apia.Memory;
using Apia.Memory.Entities;

namespace Apia.Query;

/// <summary>Counts of the entities that a recall gives, each of them being read.</summary>
public sealed class RecallEntityCounts(IRecall recall) : IEntityCounts
{
    public async Task<int> Count<T>(IReadOnlyList<Expression<Func<T, bool>>> conditions) => await
        MatchingEntities(
            recall.Entities<T>(),
            conditions
        ).CountAsync();

    /// <summary>The entities to count.</summary>
    private static IAsyncEnumerable<T> MatchingEntities<T>(
        IEntities<T> entities,
        IReadOnlyList<Expression<Func<T, bool>>> conditions
    ) =>
        // Blobs are read whole or by id alone, so a count without a condition asks for all.
        conditions.Count == 0
            ? entities.All()
            : entities.Matching(
                conditions.ToArray()
            );
}
