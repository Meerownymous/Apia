using Apia.Memory.Vault;
using Apia.Query;

namespace Apia.Memory;

/// <summary>
/// What a query answers itself through: the recall it was asked on, exposing the vaults of the entity
/// types the query named and those alone. A read beyond them stops with a message naming the query and
/// the type, so an undeclared read is an error the first test raises and the message carries its own
/// fix — see docs/adr/0006-scopes-hold-for-overrides.md.
/// <para>
/// Everything else reaches the recall beneath as it came, so a query reads the branch's staged changes
/// and every scope in force exactly as the use case asking it does. A query it asks in turn answers
/// through the vaults of that query's own declaration, which is what makes a declaration the one
/// statement of what the query named reads: a caller names the types it reads itself, and the queries
/// it asks name theirs.
/// </para>
/// </summary>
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
