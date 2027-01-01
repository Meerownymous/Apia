using System.Collections.Concurrent;
using System.Linq.Expressions;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Entities;
using Apia.Query;
using Apia.Sources;
using OneOf;
using Replycate;

namespace Apia.Memory.Branch;

/// <summary>Branch that remembers each entity read by id until it saves or deletes.</summary>
public sealed class RememberingBranch(IBranch inner) : IBranch
{
#pragma warning disable SNIP1030_MutableState
    private Lazy<IRecall> recall = new(() => new RememberingRecall(inner.Recall()));
#pragma warning restore SNIP1030_MutableState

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

    /// <summary>Recall that remembers each entity read by id.</summary>
    private sealed class RememberingRecall(IRecall inner) : IRecall
    {
        private readonly StickyObjectSource entities = new();

        public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) => inner.Aggregate(query);

        public Task<T> Projection<T>(IProjectionQuery<T> query) => inner.Projection(query);

        public IEntities<T> Entities<T>() =>
            entities.Object<IEntities<T>, IRecall>(
                inner,
                static recall => new RememberingEntities<T>(recall.Entities<T>())
            );
    }

    /// <summary>Entities that remember each entity read by id.</summary>
    private sealed class RememberingEntities<T> : EntitiesEnvelope<T>
    {
        public RememberingEntities(IEntities<T> inner)
            : this(
                inner,
                inner.Entity,
                new ConcurrentDictionary<Guid, Task<OneOf<T, NoSuch<Guid>>>>(1, 2)
            )
        {
        }

        private RememberingEntities(
            IEntities<T> inner,
            Func<Guid, Task<OneOf<T, NoSuch<Guid>>>> idAsEntity,
            ConcurrentDictionary<Guid, Task<OneOf<T, NoSuch<Guid>>>> answers
        )
            : base(id => answers.GetOrAdd(id, idAsEntity), inner.All, inner.Matching)
        {
        }
    }
}
