using System.Collections;
using System.Linq.Expressions;
using Apia.Memory.Branch.Counts;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using OneOf;
using Replycate;

namespace Apia.Memory.Blueprint;

/// <summary>List of the conditions that the features of a blueprint pass on to the backend.</summary>
// If a feature changes the entities after they are read, there is no such list.
public sealed class ImprintedConditions<T>(IBlueprint blueprint, Expression<Func<T, bool>>[] conditions)
    : IEnumerable<Expression<Func<T, bool>>[]>
{
    public IEnumerator<Expression<Func<T, bool>>[]> GetEnumerator()
    {
        var reads = new List<(IAsyncEnumerable<T> Entities, Expression<Func<T, bool>>[] Conditions)>();
        var counts = new StoreCommitCounts(new ConditionNotingStore<CommitCount>([]));
        var entities = blueprint
            .Imprinted(
                new ConditionNotingStore<T>(reads),
                new StoreCountedReads(new EmptyStores(), counts),
                counts
            ).Matching(conditions);
        return reads.Where(read => ReferenceEquals(read.Entities, entities))
            .Select(read => read.Conditions)
            .GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Stores without entities.</summary>
    private sealed class EmptyStores : IStores
    {
        public IStore<TEntity> Store<TEntity>() => new ConditionNotingStore<TEntity>([]);
    }

    /// <summary>Store without entities that notes each stream it gives, with its conditions.</summary>
    private sealed class ConditionNotingStore<TEntity>(
        List<(IAsyncEnumerable<TEntity> Entities, Expression<Func<TEntity, bool>>[] Conditions)> reads
    )
        : StoreEnvelope<TEntity>(
            id => Task.FromResult<OneOf<Versioned<TEntity>, NoSuch<Guid>>>(new NoSuch<Guid>(id)),
            _ => Task.FromResult<IReadOnlyDictionary<Guid, Guid>>(new Dictionary<Guid, Guid>()),
            () => NotedEntities(reads, []),
            conditions => NotedEntities(reads, conditions),
            (_, _, _) => Task.CompletedTask
        )
    {
        private static IAsyncEnumerable<TEntity> NotedEntities(
            List<(IAsyncEnumerable<TEntity> Entities, Expression<Func<TEntity, bool>>[] Conditions)> reads,
            Expression<Func<TEntity, bool>>[] conditions
        )
        {
            var entities = new EmptyEntities<TEntity>();
            reads.Add((entities, conditions));
            return entities;
        }
    }

    /// <summary>Empty stream that is an object of its own.</summary>
    private sealed class EmptyEntities<TEntity> : IAsyncEnumerable<TEntity>
    {
        public IAsyncEnumerator<TEntity> GetAsyncEnumerator(CancellationToken cancellationToken) =>
            AsyncEnumerable.Empty<TEntity>()
                .GetAsyncEnumerator(cancellationToken);
    }
}
