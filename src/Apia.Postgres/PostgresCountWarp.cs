using Apia.Identity;
using Apia.Memory.Store;
using Apia.Query;
using Marten;

namespace Apia.Postgres;

/// <summary>A warp that lets Postgres count the entities for any <see cref="CountQuery{T}"/>.</summary>
// One warp serves every kind of entity, so its terms include the entity and are not nested in the query.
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
