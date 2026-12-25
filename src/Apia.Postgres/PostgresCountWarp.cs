using Apia.Identity;
using Apia.Memory.Store;
using Apia.Query;
using Marten;

namespace Apia.Postgres;

/// <summary>A warp of <see cref="CountQuery{T}"/> that counts any entity in Postgres.</summary>
// One warp answers for every entity, so its terms carry the entity and stand outside the query.
#pragma warning disable APIA6002
public sealed class PostgresCountWarp(
    IDocumentStore recallDocuments,
    IDocumentStore memorizingDocuments,
    IIdentities identities,
    IChangeStagingStores<IDocumentSession> changeStagingStores
) : ProjectionWarpEnvelope<ICountTerms, int>(
#pragma warning restore APIA6002
    (terms, recall, scopes) =>
        terms.Number(
            new PostgresEntityCounts(
                recallDocuments,
                memorizingDocuments,
                identities,
                changeStagingStores,
                scopes,
                new RecallEntityCounts(recall)
            )
        )
);
