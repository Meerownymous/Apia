using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using Apia.Memory.Store;
using Apia.Query;
using Marten;
using Marten.Schema;

namespace Apia.Postgres;

/// <summary>Warp that finds the newest entities by key through an index that begins with the key.</summary>
// The query answers if there is no such index, or if SQL would give a different answer.
#pragma warning disable APIA6002
public sealed class NewestByKeyWarp<T>(
    IDocumentStore readDocuments,
    IDocumentStore memorizingDocuments,
    IIdentities identities,
    IChangeStagingStores<IDocumentSession> changeStagingStores
) : AggregateWarpEnvelope<NewestByKeyTerms<T>, T>(
#pragma warning restore APIA6002
    (terms, recall, scopes) =>
        new AreInLanguage<T>([terms.IsAsked], scopes)
            .Holds()
            && new HasOwnTable<T>(readDocuments, identities, changeStagingStores)
                .Holds()
            && AreComparableInSql(terms)
            && IsKeyIndexed(memorizingDocuments, terms)
                ? new NewestByKeyEntities<T>(
                    Candidates(readDocuments, memorizingDocuments, terms, recall, scopes),
                    terms
                )
                : new NewestByKeyEntities<T>(recall, terms)
)
{
    private static bool AreComparableInSql(NewestByKeyTerms<T> terms) =>
        new IsEntityMember(terms.Moment.Body)
            .Holds()
            && new IsEntityMember(terms.Key.Body)
                .Holds()
            && new EntityMembers(terms.Key.Body)
                .All(member =>
                    new IsKeptInColumn(member)
                        .Holds()
                )
            && terms.Keys.Cast<object>()
                .All(key => key is { });

    private static bool IsKeyIndexed(IDocumentStore documents, NewestByKeyTerms<T> terms) =>
        new EntityMembers(terms.Key.Body)
            .Any(key =>
                new BeginsAnIndex(
                    Mapping(documents),
                    key
                ).Holds()
            );

    private static IDocumentType Mapping(IDocumentStore documents) =>
        documents.Options.FindOrResolveDocumentType(typeof(T));

    private static async IAsyncEnumerable<T> Candidates(
        IDocumentStore readDocuments,
        IDocumentStore memorizingDocuments,
        NewestByKeyTerms<T> terms,
        IRecall recall,
        IScopes scopes
    )
    {
        var stagedIds = await StagedIds(recall);
        await memorizingDocuments.Storage.Database.EnsureStorageExistsAsync(typeof(T));
        await foreach (var candidate in
            StoredCandidates(
                readDocuments,
                Mapping(memorizingDocuments),
                terms,
                scopes,
                stagedIds
            ).Concat(
                StagedCandidates(terms, recall, stagedIds)
            ).OrderBy(candidate => candidate.Id)
        )
            yield return candidate.Entity;
    }

    private static ValueTask<Guid[]> StagedIds(IRecall recall) =>
        recall.Entities<Changed>()
            .All()
            .Where(change => change.Entity == typeof(T))
            .Select(change => change.Id)
            .ToArrayAsync();

    private static async IAsyncEnumerable<(Guid Id, T Entity)> StagedCandidates(
        NewestByKeyTerms<T> terms,
        IRecall recall,
        IReadOnlyCollection<Guid> stagedIds
    )
    {
        var isAsked = new Lazy<Func<T, bool>>(() => terms.IsAsked.Compile());
        foreach (var id in stagedIds)
            foreach (var entity in await SavedEntity(recall, id))
                if (isAsked.Value(entity))
                    yield return (id, entity);
    }

    private static Task<T[]> SavedEntity(IRecall recall, Guid id) =>
        recall.Entities<T>()
            .Entity(id)
            .Match<T, NotFound, T[]>(found => [found], _ => []);

    private static PostgresResults<(Guid Id, T Entity)> StoredCandidates(
        IDocumentStore documents,
        IDocumentType mapping,
        NewestByKeyTerms<T> terms,
        IScopes scopes,
        Guid[] stagedIds
    ) =>
        new(
            documents,
            [
                new NewestByKeyRows<T>(
                    new ScopedPostgresRows<T>(documents, scopes),
                    mapping,
                    terms,
                    stagedIds
                )
            ],
            rows => $"select d.data, d.id from {rows[0]} d",
            async row =>
                (
                    row.GetGuid(1),
                    await documents.Options.Serializer()
                        .FromJsonAsync<T>(row, 0)
                ),
            []
        );
}
