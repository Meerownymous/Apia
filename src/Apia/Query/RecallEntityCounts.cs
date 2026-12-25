using System.Linq.Expressions;
using Apia.Memory;
using Apia.Memory.Entities;

namespace Apia.Query;

/// <summary>Counts that read each entity from a recall to count it.</summary>
public sealed class RecallEntityCounts(IRecall recall) : IEntityCounts
{
    public async Task<int> Count<T>(IReadOnlyList<Expression<Func<T, bool>>> conditions) => await
        MatchingEntities(
            recall.Entities<T>(),
            conditions
        ).CountAsync();

    /// <summary>The entities that satisfy every condition.</summary>
    private static IAsyncEnumerable<T> MatchingEntities<T>(
        IEntities<T> entities,
        IReadOnlyList<Expression<Func<T, bool>>> conditions
    ) =>
        // Blobs can only be read by id or all together, so a count without a condition asks for all.
        conditions.Count == 0
            ? entities.All()
            : entities.Matching(
                conditions.ToArray()
            );
}
