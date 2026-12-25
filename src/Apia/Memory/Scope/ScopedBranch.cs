using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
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

    /// <summary>Throws if the scope forbids saving the entity or replacing the stored one.</summary>
    private async Task VerifySave<T>(IScope<T> scope, T entity)
    {
        if (!scope.CanWrite(entity) || await ForbidsReplacing(scope, entity))
            throw new UnauthorizedAccessException(
                $"Cannot save {typeof(T).Name}: the scope in force does not permit writing it."
            );
    }

    /// <summary>Whether the scope forbids replacing the stored entity, if there is one.</summary>
    private Task<bool> ForbidsReplacing<T>(IScope<T> scope, T entity) =>
        inner.Entities<T>()
            .Entity(
                inner.Id(entity)
            ).Match(replaced => !scope.CanWrite(replaced), _ => false);

    /// <summary>Throws if the scope forbids removing the entity with this id.</summary>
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

    /// <summary>Exception for a change to an entity no scope covers.</summary>
    private static UnauthorizedAccessException Uncovered<T>(string change) =>
        new(
            $"Cannot {change} {typeof(T).Name}: no scope covers it, and a scoped branch changes only what a scope permits."
        );
}
