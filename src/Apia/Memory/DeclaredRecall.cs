using Apia.Memory.Vault;
using Apia.Query;

namespace Apia.Memory;

/// <summary>The recall a query answers through, exposing the vaults of the types it declared and stopping any other read with a message naming query and type.</summary>
public sealed class DeclaredRecall(IRecall inner, Type asked, IEnumerable<Type> readTypes) : IRecall
{
    public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) => inner.Aggregate(query);

    public Task<T> Projection<T>(IProjectionQuery<T> query) => inner.Projection(query);

    public IVault<T> Vault<T>()
        => readTypes.Contains(typeof(T))
            ? inner.Vault<T>()
            : throw new InvalidOperationException(
                $"{asked.Name} reads {typeof(T).Name}. Name typeof({typeof(T).Name}) in " +
                $"{asked.Name}.ReadTypes(), which lists every entity type a query reads.");
}
