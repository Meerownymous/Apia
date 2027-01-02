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
public sealed class RememberingBranch : IBranch
{
    private readonly IBranch inner;
    private readonly Lazy<IRecall> recall;
    private readonly ConcurrentStack<Action> forgets;

    public RememberingBranch(IBranch inner) : this(inner, new ConcurrentStack<Action>()) { }

    private RememberingBranch(IBranch inner, ConcurrentStack<Action> forgets)
    {
        this.inner = inner;
        this.forgets = forgets;
        recall = new(() => new RememberingRecall(inner.Recall(), forgets));
    }

    public IRecall Recall() => recall.Value;

    public async Task Save<T>(T entity)
    {
        try
        {
            await inner.Save(entity);
        }
        finally
        {
            ForgetAll();
        }
    }

    public async Task Delete<T>(Guid id)
    {
        try
        {
            await inner.Delete<T>(id);
        }
        finally
        {
            ForgetAll();
        }
    }

    public Guid Id<T>(T entity) => inner.Id(entity);

    public Task<OneOf<Committed, Stale>> Commit() => inner.Commit();

    private void ForgetAll()
    {
        foreach (var forget in forgets)
            forget();
    }

    /// <summary>Recall that remembers each entity read by id.</summary>
    private sealed class RememberingRecall(IRecall inner, ConcurrentStack<Action> forgets) : IRecall
    {
        private readonly StickyObjectSource entities = new();

        public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) => inner.Aggregate(query);

        public Task<T> Projection<T>(IProjectionQuery<T> query) => inner.Projection(query);

        public IEntities<T> Entities<T>() =>
            entities.Object<IEntities<T>, (IRecall Recall, ConcurrentStack<Action> Forgets)>(
                (inner, forgets),
                static state => new RememberingEntities<T>(state.Recall.Entities<T>(), state.Forgets)
            );
    }

    /// <summary>Entities that remember each entity read by id.</summary>
    private sealed class RememberingEntities<T> : EntitiesEnvelope<T>
    {
        public RememberingEntities(IEntities<T> inner, ConcurrentStack<Action> forgets)
            : this(
                inner,
                inner.Entity,
                new ConcurrentDictionary<Guid, Task<OneOf<T, NoSuch<Guid>>>>(1, 2),
                forgets
            )
        {
        }

        private RememberingEntities(
            IEntities<T> inner,
            Func<Guid, Task<OneOf<T, NoSuch<Guid>>>> idAsEntity,
            ConcurrentDictionary<Guid, Task<OneOf<T, NoSuch<Guid>>>> answers,
            ConcurrentStack<Action> forgets
        )
            : base(id => answers.GetOrAdd(id, idAsEntity), inner.All, inner.Matching)
        {
            forgets.Push(answers.Clear);
        }
    }
}
