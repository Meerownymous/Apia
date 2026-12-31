using System.Linq.Expressions;
using Apia.Memory.Branch.Counts;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Blueprint;

/// <summary>Counts of the entities that the features of a blueprint let through.</summary>
// The backend counts by the conditions that the features pass on to it. If a feature changes the entities after they are
// read, the recall counts.
public sealed class ImprintedEntityCounts(IBlueprint blueprint, IEntityCounts backendCounts, IEntityCounts recallCounts)
    : IEntityCounts
{
    public async Task<int> Count<T>(IReadOnlyList<Expression<Func<T, bool>>> conditions) => await
        BackendConditions(blueprint, conditions)
            .Match(
                backendCounts.Count,
                _ => recallCounts.Count(conditions)
            );

    private static OneOf<Expression<Func<T, bool>>[], None> BackendConditions<T>(
        IBlueprint blueprint,
        IReadOnlyList<Expression<Func<T, bool>>> conditions
    )
    {
        var reads = new List<(IAsyncEnumerable<T> Entities, Expression<Func<T, bool>>[] Conditions)>();
        var counts = new StoreCommitCounts(new ConditionNotingStore<CommitCount>([]));
        var entities = blueprint
            .Imprinted(
                new ConditionNotingStore<T>(reads),
                new StoreCountedReads(new UnreadStores(), counts),
                counts
            ).Matching(
                conditions.Select(condition =>
                    new ValueResolvingCondition<T>(condition)
                        .Statement()
                ).ToArray()
            );
        return reads.Where(read => ReferenceEquals(read.Entities, entities))
            .Select(read => OneOf<Expression<Func<T, bool>>[], None>.FromT0(read.Conditions))
            .FirstOrDefault(new None(typeof(T)));
    }

    /// <summary>Stores without entities.</summary>
    private sealed class UnreadStores : IStores
    {
        public IStore<T> Store<T>() => new ConditionNotingStore<T>([]);
    }

    /// <summary>Store without entities that notes each stream it gives, with its conditions.</summary>
    private sealed class ConditionNotingStore<T>(
        List<(IAsyncEnumerable<T> Entities, Expression<Func<T, bool>>[] Conditions)> reads
    )
        : StoreEnvelope<T>(
            id => Task.FromResult<OneOf<Versioned<T>, NotFound>>(new NotFound(id)),
            _ => Task.FromResult<IReadOnlyDictionary<Guid, Guid>>(new Dictionary<Guid, Guid>()),
            () => NotedEntities(reads, []),
            conditions => NotedEntities(reads, conditions),
            (_, _, _) => Task.CompletedTask
        )
    {
        private static IAsyncEnumerable<T> NotedEntities(
            List<(IAsyncEnumerable<T> Entities, Expression<Func<T, bool>>[] Conditions)> reads,
            Expression<Func<T, bool>>[] conditions
        )
        {
            var entities = new NoEntities<T>();
            reads.Add((entities, conditions));
            return entities;
        }
    }

    /// <summary>Empty stream that is an object of its own.</summary>
    private sealed class NoEntities<T> : IAsyncEnumerable<T>
    {
        public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken) =>
            AsyncEnumerable.Empty<T>()
                .GetAsyncEnumerator(cancellationToken);
    }
}
