using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>
/// The given branch within the scopes: its recall gives back what they include, and a save or removal they forbid
/// throws UnauthorizedAccessException.
/// </summary>
/// <remarks>A removal first reads the entity it tests through the given branch.</remarks>
public sealed class ScopedBranch(IBranch inner, IScopes scopes) : IBranch
{
    public IRecall Recall() =>
        new ScopedRecall(
            inner.Recall(),
            scopes
        );

    public Task Save<T>(T entity) =>
        scopes.Scope<T>()
            .Match(
                scope => scope.CanWrite(entity)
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

    private async Task Refuse<T>(IScope<T> scope, Guid id)
    {
        await inner.Entity<T>(id)
            .Switch(
                entity =>
                {
                    if (!scope.CanDelete(entity))
                        throw new UnauthorizedAccessException(
                            $"Cannot delete {typeof(T).Name} {id}: the scope in force does not permit removing it."
                        );
                },
                _ => { }
            );
    }
}
