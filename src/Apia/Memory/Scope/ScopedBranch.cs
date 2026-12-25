using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>
/// The given branch within the scopes: its recall gives back what they include, and a change they forbid throws
/// UnauthorizedAccessException.
/// </summary>
/// <remarks>Every save and removal of an entity no scope covers throws UnauthorizedAccessException as well.</remarks>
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
        inner.Entities<T>()
            .Entity(
                inner.Id(entity)
            ).Match(replaced => !scope.CanWrite(replaced), _ => false);

    /// <summary>Throws where the scope forbids removing the entity with this id.</summary>
    private async Task VerifyRemoval<T>(IScope<T> scope, Guid id)
    {
        if (
            !await inner.Entities<T>()
                .Entity(id)
                .Match(removed => scope.CanDelete(removed), notFound => true)
        )
            throw new UnauthorizedAccessException(
                $"Cannot delete {typeof(T).Name} {id}: the scope in force does not permit removing it."
            );
    }

    /// <summary>The refusal of a change to an entity that no scope covers.</summary>
    private static UnauthorizedAccessException Uncovered<T>(string change) =>
        new(
            $"Cannot {change} {typeof(T).Name}: no scope covers it, and a scoped branch changes only what a scope permits."
        );
}
