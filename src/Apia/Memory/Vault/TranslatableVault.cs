using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Vault;

/// <summary>
/// Read access to the entities of type T through conditions stated in Apia's condition language, so
/// that the backend beneath translates every condition it is handed and a condition answers the same
/// wherever it is read. A read by id and a read of every entity narrow by nothing and go down as they
/// came.
/// </summary>
public sealed class TranslatableVault<T>(IVault<T> inner) : IVault<T>
{
    public Task<OneOf<T, NotFound>> Entity(Guid id) => inner.Entity(id);

    public IAsyncEnumerable<T> All() => inner.All();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions)
        => inner.Matching(
            conditions.Select(condition => new TranslatableCondition<T>(condition).Statement()).ToArray());
}
