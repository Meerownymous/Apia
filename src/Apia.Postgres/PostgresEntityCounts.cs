using System.Linq.Expressions;
using Apia.Identity;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using Apia.Memory.Store;
using Apia.Query;
using Marten;

namespace Apia.Postgres;

/// <summary>Counts of entities that Postgres makes in SQL.</summary>
// If SQL cannot answer, for an added store or a condition outside the condition language, the inner counts do.
public sealed class PostgresEntityCounts(
    IDocumentStore recallDocuments,
    IDocumentStore memorizingDocuments,
    IIdentities identities,
    IChangeStagingStores<IDocumentSession> changeStagingStores,
    IScopes scopes,
    IEntityCounts inner
) : IEntityCounts
{
    public Task<int> Count<T>(IReadOnlyList<Expression<Func<T, bool>>> conditions) =>
        HasTable<T>(recallDocuments, identities, changeStagingStores) && AreInLanguage(conditions, scopes)
            ? RowCount(recallDocuments, memorizingDocuments, conditions, scopes)
            : inner.Count(conditions);

    /// <summary>Whether Marten has a table for the entity: it has an id, and no added store keeps it.</summary>
    private static bool HasTable<T>(
        IDocumentStore recallDocuments,
        IIdentities identities,
        IChangeStagingStores<IDocumentSession> changeStagingStores
    )
    {
        using var session = recallDocuments.LightweightSession();
        return identities.Identity<T>()
            .Match(_ => true, _ => false)
                && changeStagingStores.Store<T>(session)
                    .Match(_ => false, _ => true);
    }

    /// <summary>Whether the conditions and that of the scope are all in Apia's condition language.</summary>
    private static bool AreInLanguage<T>(IReadOnlyList<Expression<Func<T, bool>>> conditions, IScopes scopes) =>
        conditions
            .Append(
                new IsInScope<T>(scopes)
                    .Statement()
            ).All(condition =>
                new IsInLanguage<T>(
                    new ValueResolvingCondition<T>(condition)
                        .Statement()
                ).Holds()
            );

    /// <summary>The number of rows in the scopes that satisfy the conditions.</summary>
    private static async Task<int> RowCount<T>(
        IDocumentStore recallDocuments,
        IDocumentStore memorizingDocuments,
        IReadOnlyList<Expression<Func<T, bool>>> conditions,
        IScopes scopes
    )
    {
        // A replica cannot create a table, so the primary creates it if it is missing.
        await memorizingDocuments.Storage.Database.EnsureStorageExistsAsync(typeof(T));
        return await new PostgresNumber(
            recallDocuments,
            new ScopedPostgresRows<T>(
                recallDocuments,
                scopes,
                conditions.Select(condition => new AsCondition<T>(condition))
                    .ToArray<ICondition<T>>()
            ),
            entities => $"select count(*)::int from {entities} e"
        ).Value();
    }
}
