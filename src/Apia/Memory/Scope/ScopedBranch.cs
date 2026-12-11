using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>
/// The given branch within the scopes: its recall gives back what they include, and a save or removal they forbid
/// throws UnauthorizedAccessException.
/// </summary>
/// <remarks>
/// A save is held to the entity it replaces as well, and a removal to the one it removes; each reads that entity
/// through the given branch, and the commit rests on the read.
/// </remarks>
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
                _ => Task.CompletedTask
            );
        await inner.Save(entity);
    }

    public async Task Delete<T>(Guid id)
    {
        await scopes.Scope<T>()
            .Match(
                scope => VerifyRemoval(scope, id),
                _ => Task.CompletedTask
            );
        await inner.Delete<T>(id);
    }

    public Guid Id<T>(T entity) => inner.Id(entity);

    public Task<OneOf<Committed, Stale>> Commit() => inner.Commit();

    /// <summary>Throws where the scope forbids writing the entity, or the one it replaces.</summary>
    private async Task VerifySave<T>(IScope<T> scope, T entity)
    {
        if (!scope.CanWrite(entity) || await ForbidsReplacing(scope, entity))
            throw new UnauthorizedAccessException(
                $"Cannot save {typeof(T).Name}: the scope in force does not permit writing it."
            );
    }

    /// <summary>Whether the scope forbids writing the entity that this one replaces.</summary>
    private Task<bool> ForbidsReplacing<T>(IScope<T> scope, T entity) =>
        inner.Entity<T>(
            inner.Id(entity)
        )
            .Match(replaced => !scope.CanWrite(replaced), _ => false);

    /// <summary>Throws where the scope forbids removing the entity with this id.</summary>
    private async Task VerifyRemoval<T>(IScope<T> scope, Guid id)
    {
        var permitted = await inner.Entity<T>(id)
            .Match(removed => scope.CanDelete(removed), _ => true);
        if (!permitted)
            throw new UnauthorizedAccessException(
                $"Cannot delete {typeof(T).Name} {id}: the scope in force does not permit removing it."
            );
    }
}
