using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>
/// The given branch within the scopes: its recall gives back what they include, and a save or removal they forbid
/// throws UnauthorizedAccessException, as does every save and removal of an entity no scope covers.
/// </summary>
/// <remarks>
/// A save is held to the entity it replaces as well, and a removal to the one it removes; each reads that entity
/// through the given branch, and the commit rests on the read. An entity no scope covers reads as it is stored.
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
                _ => throw Uncovered<T>("save")
            );
        await inner.Save(entity);
    }

    public async Task Delete<T>(Guid id)
    {
        await scopes.Scope<T>()
            .Match(
                scope => VerifyRemoval(scope, id),
                _ => throw Uncovered<T>("delete")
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
        if (
            !await inner.Entity<T>(id)
                .Match(removed => scope.CanDelete(removed), _ => true)
        )
            throw new UnauthorizedAccessException(
                $"Cannot delete {typeof(T).Name} {id}: the scope in force does not permit removing it."
            );
    }

    /// <summary>The refusal of a change to an entity that no scope covers.</summary>
    private static UnauthorizedAccessException Uncovered<T>(string change) =>
        new($"Cannot {change} {typeof(T).Name}: no scope covers it, and a scoped branch changes only what a scope permits.");
}
