using System.Linq.Expressions;
using Apia.Identity;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using Apia.Memory.Store;
using Apia.Query;
using Marten;

namespace Apia.Postgres;

/// <summary>
/// Counts within the scopes that Postgres makes from its tables; the inner ones count what no table or statement holds.
/// </summary>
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

    /// <summary>Whether the entity stands in a table of Marten: it has an id, and no added store keeps it.</summary>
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

    /// <summary>Whether Apia's condition language holds the conditions and that of the scope.</summary>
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

    /// <summary>The number of rows within the scopes that meet the conditions.</summary>
    private static async Task<int> RowCount<T>(
        IDocumentStore recallDocuments,
        IDocumentStore memorizingDocuments,
        IReadOnlyList<Expression<Func<T, bool>>> conditions,
        IScopes scopes
    )
    {
        // A replica takes no table, so the primary creates a missing one.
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
