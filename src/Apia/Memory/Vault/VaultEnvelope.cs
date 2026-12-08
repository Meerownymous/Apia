using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Vault;

/// <summary>Answers as the given <see cref="IVault{T}"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class VaultEnvelope<T> : IVault<T>
{
    private readonly IVault<T> inner;

    /// <summary>Answers as the one given.</summary>
    public VaultEnvelope(IVault<T> inner) => this.inner = inner;

    public Task<OneOf<T, NotFound>> Entity(Guid id) => inner.Entity(id);

    public IAsyncEnumerable<T> All() => inner.All();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) => inner.Matching(conditions);
}
