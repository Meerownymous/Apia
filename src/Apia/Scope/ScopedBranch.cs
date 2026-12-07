using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Query;
using OneOf;

namespace Apia.Scope;

/// <summary>
/// A unit of work that throws UnauthorizedAccessException for a save or removal the scope forbids and reads
/// through a scoped recall.
/// </summary>
public sealed class ScopedBranch<TFilter>(
    IBranch inner,
    IWarps warps,
    IScopes<TFilter> scopes,
    TFilter filter
)
    : IBranch
{
    public IRecall Recall() => new ScopeRecall<TFilter>(inner.Recall(), warps, scopes, filter);

    public Task Save<T>(T entity) =>
        scopes.Scope<T>()
            .Match(
                scope => scope.CanWrite(entity, filter)
                    ? inner.Save(entity)
                    : throw new UnauthorizedAccessException(
                        $"Cannot save {typeof(T).Name}: the scope in force does not permit writing it."
                    ),
                _ => inner.Save(entity)
            );

    public async Task Delete<T>(Guid id)
    {
        await scopes.Scope<T>()
            .Match(
                scope => Refuse(scope, id),
                _ => Task.CompletedTask
            );
        await inner.Delete<T>(id);
    }

    public Task<OneOf<Committed, Stale>> Commit() => inner.Commit();

    private async Task Refuse<T>(IScope<T, TFilter> scope, Guid id) => await
        inner.Recall()
            .Vault<T>()
            .Entity(id)
            .Switch(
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
