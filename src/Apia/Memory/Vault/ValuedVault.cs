using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Vault;

/// <summary>
/// Read access to the entities of type T through conditions in which every piece the entity read is
/// not named in stands as the value it evaluates to, so that the backend beneath reads a value the way
/// every other backend reads it. A read by id and a read of every entity narrow by nothing and go down
/// as they came.
/// </summary>
public sealed class ValuedVault<T>(IVault<T> inner) : IVault<T>
{
    public Task<OneOf<T, NotFound>> Entity(Guid id) => inner.Entity(id);

    public IAsyncEnumerable<T> All() => inner.All();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions)
        => inner.Matching(
            conditions.Select(condition => new ValuedCondition<T>(condition).Statement()).ToArray());
}
