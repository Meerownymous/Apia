using System.Reflection;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using Apia.Memory.Store;
using Apia.Query;
using Marten;
using Marten.Schema;

namespace Apia.Postgres;

/// <summary>Warp that finds the newest entities by key through an index that begins with the key.</summary>
// The query answers if there is no such index, or if SQL would give a different answer. SQL gives the rows unsorted,
// because Postgres would sort many of them on disk.
#pragma warning disable APIA6002_WarpTerms
public sealed class NewestByKeyWarp<T>(
    IDocumentStore recallDocuments,
    IDocumentStore memorizingDocuments,
    IIdentities identities,
    IBlueprint blueprint,
    IChangeStagingStores<IDocumentSession> changeStagingStores
) : AggregateWarpEnvelope<NewestByKeyTerms<T>, T>(
#pragma warning restore APIA6002_WarpTerms
#pragma warning disable APIA7003_WarpRecall // it reads through its recall where SQL would answer differently
    (terms, recall, scopes) =>
#pragma warning restore APIA7003_WarpRecall
        new AreInLanguage<T>([terms.IsAsked], scopes)
            .Holds()
            && new HasOwnTable<T>(recallDocuments, identities, changeStagingStores)
                .Holds()
            && new IsReadUnchanged<T>(blueprint, terms.IsAsked)
                .Holds()
            && new EntityMembers(terms.Moment.Body)
                .Any(moment =>
                    new IsWrittenAsMoment(
                        memorizingDocuments.Options.Serializer(),
                        moment
                    ).Holds()
                )
            && new EntityMembers(terms.Key.Body)
                .Any(key => IsFoundByIndex(memorizingDocuments, key))
                ? new NewestByKeyEntities<T>(
                    NewestFirst(recallDocuments, memorizingDocuments, terms, scopes),
                    terms
                )
                : new NewestByKeyEntities<T>(recall, terms)
)
{
    private static bool IsFoundByIndex(IDocumentStore documents, MemberInfo key) =>
        new IsKeptInColumn(key)
            .Holds()
            && new BeginsAnIndex(
                Mapping(documents),
                key
            ).Holds();

    private static IDocumentType Mapping(IDocumentStore documents) =>
        documents.Options.FindOrResolveDocumentType(typeof(T));

    private static async IAsyncEnumerable<T> NewestFirst(
        IDocumentStore recallDocuments,
        IDocumentStore memorizingDocuments,
        NewestByKeyTerms<T> terms,
        IScopes scopes
    )
    {
        await memorizingDocuments.Storage.Database.EnsureStorageExistsAsync(typeof(T));
        var moment = terms.Moment.Compile();
        await foreach (
            var candidate in
                new PostgresResults<(Guid Id, T Entity)>(
                    recallDocuments,
                    [
                        new NewestByKeyRows<T>(
                            new ScopedPostgresRows<T>(recallDocuments, scopes),
                            Mapping(memorizingDocuments),
                            terms
                        )
                    ],
                    rows => $"select d.data, d.id from {rows[0]} d",
                    async row =>
                        (
                            row.GetGuid(1),
                            await recallDocuments.Options.Serializer()
                                .FromJsonAsync<T>(row, 0)
                        ),
                    []
                ).OrderByDescending(candidate => moment(candidate.Entity))
                    .ThenByDescending(candidate => candidate.Id)
        )
            yield return candidate.Entity;
    }
}
