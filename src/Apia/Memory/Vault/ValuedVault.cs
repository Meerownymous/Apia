using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Vault;

/// <summary>
/// Read access to the entities of type T that hands the backend every condition with its values evaluated.
/// </summary>
public sealed class ValuedVault<T>(IVault<T> inner) : IVault<T>
{
    public Task<OneOf<T, NotFound>> Entity(Guid id) => inner.Entity(id);

    public IAsyncEnumerable<T> All() => inner.All();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions)
        => inner.Matching(
            conditions.Select(condition => new ValuedCondition<T>(condition).Statement()).ToArray()
        );
}
