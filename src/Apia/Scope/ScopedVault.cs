using System.Linq.Expressions;
using Apia.Memory.Store;
using Apia.Memory.Vault;
using OneOf;

namespace Apia.Scope;

/// <summary>
/// Read access to the entities of type T a scope lets through. An id outside the scope reads as
/// <see cref="NotFound"/>, indistinguishable from a genuine miss. Where the scope states its rule as a
/// condition, that condition goes into the backend: on its own for <see cref="All"/>, and beside the
/// caller's for <see cref="Matching"/>, so a backend that understands conditions answers both in one
/// question. Where the scope states no condition, it is applied to what the backend sent.
/// </summary>
public sealed class ScopedVault<T, TFilter>(IVault<T> inner, IScope<T, TFilter> scope, TFilter filter)
    : IVault<T>
{
    public async Task<OneOf<T, NotFound>> Entity(Guid id)
        => (await inner.Entity(id)).Match<OneOf<T, NotFound>>(
            entity => scope.Includes(entity, filter) ? entity : new NotFound(),
            missing => missing);

    public IAsyncEnumerable<T> All()
        => scope.Condition(filter).Match(
            condition => inner.Matching(condition),
            _ => IncludedEntities(inner.All()));

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions)
        => scope.Condition(filter).Match(
            stated => inner.Matching(conditions.Append(stated).ToArray()),
            _ => IncludedEntities(inner.Matching(conditions)));

    private IAsyncEnumerable<T> IncludedEntities(IAsyncEnumerable<T> entities)
        => entities.Where(entity => scope.Includes(entity, filter));
}
