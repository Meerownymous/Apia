using Apia.Memory;
using Apia.Memory.Blobs;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>
/// Branch that reads only what the scopes include and throws UnauthorizedAccessException for a forbidden change.
/// </summary>
/// <remarks>Every change to an entity that no scope covers throws UnauthorizedAccessException too.</remarks>
public sealed class ScopedBranch(IBranch inner, IScopes scopes) : IBranch
{
    public IRecall Recall() =>
        new ScopedRecall(
            inner.Recall(),
            scopes
        );

    public async Task Save<T>(T entity)
    {
        await scopes.Scope<T>()
            .Match(
                scope => VerifySave(scope, entity),
                _ => throw UncoveredEntityException<T>("save")
            );
        await inner.Save(entity);
    }

    public async Task Delete<T>(Guid id)
    {
        await scopes.Scope<T>()
            .Match(
                scope => VerifyRemoval(scope, id),
                _ => throw UncoveredEntityException<T>("delete")
            );
        await inner.Delete<T>(id);
    }

    public Guid Id<T>(T entity) => inner.Id(entity);

    public Task<OneOf<Committed, Stale>> Commit() => inner.Commit();

    private async Task VerifySave<T>(IScope<T> scope, T entity)
    {
        if (!scope.CanWrite(entity) || await ForbidsReplacing(scope, entity))
            throw new UnauthorizedAccessException(
                $"Cannot save {typeof(T).Name}: the scope in force does not permit writing it."
            );
    }

    private Task<bool> ForbidsReplacing<T>(IScope<T> scope, T entity) =>
        IsStoredAndForbidden<T>(
            inner.Id(entity),
            replaced => !scope.CanWrite(replaced)
        );

    private async Task VerifyRemoval<T>(IScope<T> scope, Guid id)
    {
        if (await IsStoredAndForbidden<T>(id, removed => !scope.CanDelete(removed)))
            throw new UnauthorizedAccessException(
                $"Cannot delete {typeof(T).Name} {id}: the scope in force does not permit removing it."
            );
    }

    private async Task<bool> IsStoredAndForbidden<T>(Guid id, Func<T, bool> isForbidden)
    {
        var stored = await inner.Entities<T>()
            .Entity(id);
        return stored is { Value: NotFound }
            ? await IsIncompleteAndForbidden(id, isForbidden)
            : stored.Match(isForbidden, _ => false);
    }

    private Task<bool> IsIncompleteAndForbidden<T>(Guid id, Func<T, bool> isForbidden) =>
        IsBlob(typeof(T))
            ? inner.Entities<IncompleteNewBlob<T>>()
                .Entity(id)
                .Match(
                    incomplete =>
                        incomplete(new JoinedScopes())
                            .Any(isForbidden),
                    _ => false
                )
            : inner.Entities<IncompleteNewBlob<IBlob<T>>>()
                .Entity(id)
                .Match(
                    incomplete =>
                        incomplete(new JoinedScopes())
                            .Any(blob =>
                                isForbidden(blob.Details())
                            ),
                    _ => false
                );

    private static bool IsBlob(Type entity) =>
        entity.IsGenericType && entity.GetGenericTypeDefinition() == typeof(IBlob<>);

    private static UnauthorizedAccessException UncoveredEntityException<T>(string change) =>
        new(
            $"Cannot {change} {typeof(T).Name}: no scope covers it, and a scoped branch changes only what a scope permits."
        );
}
