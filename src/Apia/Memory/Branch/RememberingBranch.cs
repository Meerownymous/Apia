using System.Collections.Concurrent;
using System.Linq.Expressions;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Memory.Entities;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>A branch that answers a repeated read by id with the entity it read before, until it saves or deletes.</summary>
/// <remarks>
/// A decorator that tests what it removes, such as <see cref="Apia.Scope.ScopedBranch{TFilter}"/>, reads the
/// entity through it, so a use case that reads what it then removes pays one read for both.
/// </remarks>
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

    public Task<OneOf<Committed, Stale>> Commit() => inner.Commit();

    /// <summary>The given recall, each type's entities answering a repeated read by id with the entity it read before.</summary>
    private sealed class RememberingRecall(IRecall inner) : IRecall
    {
        private readonly ConcurrentDictionary<Type, object> entities = new();

        public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) => inner.Aggregate(query);

        public Task<T> Projection<T>(IProjectionQuery<T> query) => inner.Projection(query);

        public IEntities<T> Entities<T>() =>
            (IEntities<T>)entities.GetOrAdd(
                typeof(T),
                static (_, recall) => new RememberingEntities<T>(recall.Entities<T>()),
                inner
            );
    }

    /// <summary>The given entities, answering a repeated read by id with the entity it read before.</summary>
    private sealed class RememberingEntities<T>(IEntities<T> inner) : IEntities<T>
    {
        private readonly ConcurrentDictionary<Guid, Task<OneOf<T, NotFound>>> read = new();

        public Task<OneOf<T, NotFound>> Entity(Guid id) => read.GetOrAdd(id, inner.Entity);

        public IAsyncEnumerable<T> All() => inner.All();

        public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) => inner.Matching(conditions);
    }
}
