using Apia.Memory.Vault;
using Apia.Query;

namespace Apia.Memory;

/// <summary>
/// What a query answers itself through: the recall it was asked on, holding out the vaults of the
/// entity types the query named and those alone. A read beyond them stops with a message naming the
/// query and the type, so an undeclared read is an error the first test raises and the message carries
/// its own fix — see docs/adr/0006-scopes-hold-for-overrides.md.
/// <para>
/// Everything else reaches the recall beneath as it came, so a query reads the branch's staged changes
/// and every scope in force exactly as the use case asking it does, and a query it asks in turn
/// answers through the vaults of its own declaration.
/// </para>
/// </summary>
public sealed class DeclaredRecall(IRecall inner, Type query, IEnumerable<Type> readTypes) : IRecall
{
    public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> asked) => inner.Aggregate(asked);

    public Task<T> Projection<T>(IProjectionQuery<T> asked) => inner.Projection(asked);

    public IVault<T> Vault<T>()
        => readTypes.Contains(typeof(T))
            ? inner.Vault<T>()
            : throw new InvalidOperationException(
                $"{query.Name} reads {typeof(T).Name}. Name typeof({typeof(T).Name}) in " +
                $"{query.Name}.ReadTypes(), which lists every entity type a query reads.");
}
