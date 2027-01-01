using System.Linq.Expressions;
using Apia.Identity;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using Apia.Memory.Store;
using Apia.Query;
using Marten;

namespace Apia.Postgres;

/// <summary>Counts of entities that Postgres works out in SQL.</summary>
// The inner counts answer if the entity has an added store or a condition is outside the condition language.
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
        new HasOwnTable<T>(recallDocuments, identities, changeStagingStores)
            .Holds()
            && new AreInLanguage<T>(conditions, scopes)
                .Holds()
                ? MatchingRowCount(recallDocuments, memorizingDocuments, conditions, scopes)
                : inner.Count(conditions);

    private static async Task<int> MatchingRowCount<T>(
        IDocumentStore recallDocuments,
        IDocumentStore memorizingDocuments,
        IReadOnlyList<Expression<Func<T, bool>>> conditions,
        IScopes scopes
    )
    {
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
