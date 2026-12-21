using System.Collections.Concurrent;
using System.Linq.Expressions;
using Apia.Kinds;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Memory.Entities;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>
/// The given branch, answering a repeated read by id with the entity it read before, until it saves or deletes.
/// </summary>
public sealed class RememberingBranch(IBranch inner) : IBranch
{
    private Lazy<IRecall> recall = new(() => new RememberingRecall(inner.Recall()));

    public IRecall Recall() => recall.Value;

    public Task Save<T>(T entity)
    {
        recall = new(() => new RememberingRecall(inner.Recall()));
        return inner.Save(entity);
    }

    public Task Delete<T>(Guid id)
    {
        recall = new(() => new RememberingRecall(inner.Recall()));
        return inner.Delete<T>(id);
    }

    public Guid Id<T>(T entity) => inner.Id(entity);

    public Task<OneOf<Committed, Stale>> Commit() => inner.Commit();

    /// <summary>The given recall, its entities answering a repeated read by id with the entity it read before.</summary>
    private sealed class RememberingRecall(IRecall inner) : IRecall
    {
        // Made for each branch, and a branch reads few kinds of entities.
        private readonly KeptKindValues entities = new(
            new ConcurrentDictionary<Type, object>(1, 2)
        );

        public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) => inner.Aggregate(query);

        public Task<T> Projection<T>(IProjectionQuery<T> query) => inner.Projection(query);

        public IEntities<T> Entities<T>() =>
            entities.Value(
                inner,
                static recall => new RememberingEntities<T>(recall.Entities<T>())
            );
    }

    /// <summary>The given entities, answering a repeated read by id with the entity it read before.</summary>
    private sealed class RememberingEntities<T> : EntitiesEnvelope<T>
    {
        /// <summary>The given entities, with no answer yet.</summary>
        public RememberingEntities(IEntities<T> inner)
            : this(
                inner,
                inner.Entity,
                new ConcurrentDictionary<Guid, Task<OneOf<T, NotFound>>>(1, 2)
            )
        {
        }

        private RememberingEntities(
            IEntities<T> inner,
            Func<Guid, Task<OneOf<T, NotFound>>> idAsEntity,
            ConcurrentDictionary<Guid, Task<OneOf<T, NotFound>>> answers
        )
            : base(id => answers.GetOrAdd(id, idAsEntity), inner.All, inner.Matching)
        {
        }
    }
}
