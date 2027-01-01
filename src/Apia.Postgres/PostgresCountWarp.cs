using Apia.Identity;
using Apia.Memory.Blueprint;
using Apia.Memory.Store;
using Apia.Query;
using Marten;

namespace Apia.Postgres;

/// <summary>Warp that lets Postgres count the entities for any <see cref="CountQuery{T}"/>.</summary>
// One warp serves every kind of entity, so its terms include the entity and are not nested in the query.
#pragma warning disable APIA6002_WarpTerms
public sealed class PostgresCountWarp(
    IDocumentStore recallDocuments,
    IDocumentStore memorizingDocuments,
    IIdentities identities,
    IBlueprint blueprint,
    IChangeStagingStores<IDocumentSession> changeStagingStores
) : ProjectionWarpEnvelope<ICountTerms, int>(
#pragma warning restore APIA6002_WarpTerms
#pragma warning disable APIA7003_WarpRecall // it counts through its recall where SQL would answer differently
    (terms, recall, scopes) =>
#pragma warning restore APIA7003_WarpRecall
        terms.Number(
            new ImprintedEntityCounts(
                blueprint,
                new PostgresEntityCounts(
                    recallDocuments,
                    memorizingDocuments,
                    identities,
                    changeStagingStores,
                    scopes,
                    new RecallEntityCounts(recall)
                ),
                new RecallEntityCounts(recall)
            )
        )
);
