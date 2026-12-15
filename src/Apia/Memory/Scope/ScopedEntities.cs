using System.Linq.Expressions;
using Apia.Memory.Store;
using Apia.Memory.Entities;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>
/// The given entities as far as the scope includes them; an id outside it reads as <see cref="NotFound"/>.
/// </summary>
public sealed class ScopedEntities<T>(IEntities<T> inner, IScope<T> scope)
    : EntitiesEnvelope<T>(
        async id => await
            inner.Entity(id)
                .Match(
                    OneOf<T, NotFound> (entity) => scope.Includes(entity) ? entity : new NotFound(id),
                    missing => missing
                ),
        () =>
            scope.Condition()
                .Match(
                    condition => inner.Matching(condition),
                    _ => IncludedEntities(scope, inner.All())
                ),
        conditions =>
            scope.Condition()
                .Match(
                    stated =>
                        inner.Matching(
                            conditions.Append(stated)
                                .ToArray()
                        ),
                    _ =>
                        IncludedEntities(
                            scope,
                            inner.Matching(conditions)
                        )
                )
    )
{
    /// <summary>The entities that the scope includes.</summary>
    private static IAsyncEnumerable<T> IncludedEntities(IScope<T> scope, IAsyncEnumerable<T> entities) =>
        entities.Where(entity => scope.Includes(entity));
}
