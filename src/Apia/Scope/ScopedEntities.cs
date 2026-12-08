using System.Linq.Expressions;
using Apia.Memory.Store;
using Apia.Memory.Entities;
using OneOf;

namespace Apia.Scope;

/// <summary>
/// Read access to the entities of type T a scope lets through; an id outside the scope reads as <see
/// cref="NotFound"/>.
/// </summary>
public sealed class ScopedEntities<T, TFilter>(IEntities<T> inner, IScope<T, TFilter> scope, TFilter filter)
    : IEntities<T>
{
    public async Task<OneOf<T, NotFound>> Entity(Guid id) => await
        inner.Entity(id)
            .Match(
                OneOf<T, NotFound> (entity) => scope.Includes(entity, filter) ? entity : new NotFound(id),
                missing => missing
            );

    public IAsyncEnumerable<T> All() =>
        scope.Condition(filter)
            .Match(
                condition => inner.Matching(condition),
                _ => IncludedEntities(inner.All())
            );

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
        scope.Condition(filter)
            .Match(
                stated =>
                    inner.Matching(
                        conditions.Append(stated)
                            .ToArray()
                    ),
                _ =>
                    IncludedEntities(
                        inner.Matching(conditions)
                    )
            );

    private IAsyncEnumerable<T> IncludedEntities(IAsyncEnumerable<T> entities) =>
        entities.Where(entity => scope.Includes(entity, filter));
}
