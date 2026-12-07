using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Vault;

/// <summary>Read access to the entities of type T that holds every condition to Apia's condition language.</summary>
public sealed class TranslatableVault<T>(IVault<T> inner) : IVault<T>
{
    public Task<OneOf<T, NotFound>> Entity(Guid id) => inner.Entity(id);

    public IAsyncEnumerable<T> All() => inner.All();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions)
        => inner.Matching(
            conditions.Select(condition => new TranslatableCondition<T>(condition).Statement()).ToArray()
        );
}
