using System.Linq.Expressions;
using Apia.Identity;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using Apia.Memory.Store;
using Apia.Query;
using Marten;

namespace Apia.Postgres;

/// <summary>Counts of entities, made by Postgres in SQL.</summary>
// For an added store or a condition outside the condition language, the inner counts answer.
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
        HasOwnTable<T>(recallDocuments, identities, changeStagingStores) && AreInLanguage(conditions, scopes)
            ? MatchingRowCount(recallDocuments, memorizingDocuments, conditions, scopes)
            : inner.Count(conditions);

    private static bool HasOwnTable<T>(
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

    private static async Task<int> MatchingRowCount<T>(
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
