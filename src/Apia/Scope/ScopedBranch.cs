using System.Linq.Expressions;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Memory.Vault;
using Apia.Query;
using OneOf;

namespace Apia.Scope;

/// <summary>
/// A unit of work that throws UnauthorizedAccessException for a save or removal the scope forbids and reads
/// through a scoped recall.
/// </summary>
/// <remarks>
/// A removal tests the entity the branch last read under that id, and reads it only where the branch has not:
/// a use case that reads what it then removes pays one read for both.
/// </remarks>
public sealed class ScopedBranch<TFilter>(
    IBranch inner,
    IWarps warps,
    IScopes<TFilter> scopes,
    TFilter filter
)
    : IBranch
{
    private readonly Dictionary<(Type, Guid), object> read = [];

    public IRecall Recall() =>
        new ScopeRecall<TFilter>(
            new RememberingRecall(inner.Recall(), read),
            warps,
            scopes,
            filter
        );

    public Task Save<T>(T entity)
    {
        read.Clear();
        return scopes.Scope<T>()
            .Match(
                scope => scope.CanWrite(entity, filter)
                    ? inner.Save(entity)
                    : throw new UnauthorizedAccessException(
                        $"Cannot save {typeof(T).Name}: the scope in force does not permit writing it."
                    ),
                _ => inner.Save(entity)
            );
    }

    public async Task Delete<T>(Guid id)
    {
        await scopes.Scope<T>()
            .Match(
                scope => Refuse(scope, id),
                _ => Task.CompletedTask
            );
        read.Remove((typeof(T), id));
        await inner.Delete<T>(id);
    }

    public Task<OneOf<Committed, Stale>> Commit() => inner.Commit();

    private async Task Refuse<T>(IScope<T, TFilter> scope, Guid id)
    {
        var stored = read.TryGetValue((typeof(T), id), out var seen) && seen is Seen<T> remembered
            ? remembered.Entity
            : await inner.Entity<T>(id);
        stored.Switch(
            entity =>
            {
                if (!scope.CanDelete(entity, filter))
                    throw new UnauthorizedAccessException(
                        $"Cannot delete {typeof(T).Name} {id}: the scope in force does not permit removing it."
                    );
            },
            _ => { }
        );
    }

    /// <summary>The branch's recall, noting each entity it hands out by id.</summary>
    private sealed class RememberingRecall(IRecall inner, Dictionary<(Type, Guid), object> read) : IRecall
    {
        public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) => inner.Aggregate(query);

        public Task<T> Projection<T>(IProjectionQuery<T> query) => inner.Projection(query);

        public IVault<T> Vault<T>() => new RememberingVault<T>(inner.Vault<T>(), read);
    }

    /// <summary>The vault of the branch's recall, noting each entity it hands out by id.</summary>
    private sealed class RememberingVault<T>(IVault<T> inner, Dictionary<(Type, Guid), object> read) : IVault<T>
    {
        public async Task<OneOf<T, NotFound>> Entity(Guid id)
        {
            var stored = await inner.Entity(id);
            stored.Switch(
                entity => read[(typeof(T), id)] = new Seen<T>(entity),
                _ => { }
            );
            return stored;
        }

        public IAsyncEnumerable<T> All() => inner.All();

        public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) => inner.Matching(conditions);
    }

    /// <summary>An entity the branch's recall handed out by id.</summary>
    private sealed record Seen<T>(T Entity);
}
