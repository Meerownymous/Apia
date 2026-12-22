using Marten;
using Marten.Schema;

namespace Apia.Postgres;

/// <summary>
/// The fact that a <see cref="RestoringUpsertOperation"/> writes a soft deleted document whole, as Marten would.
/// </summary>
public sealed class IsRestoredByUpsert(IDocumentSession session, IDocumentType mapping)
    : FactEnvelope(() =>
        new KeepsDeletedRows(mapping)
            .Holds()
            // A listener looks for the documents among the operations of Marten.
            && session.Listeners.Count == 0
            // Marten states its partitions and revisions on the class of its mapping alone, null where it has none.
#pragma warning disable STRICT1016, STRICT1022
            && mapping is DocumentMapping { Partitioning: null, UseNumericRevisions: false, UseOptimisticConcurrency: false }
#pragma warning restore STRICT1016, STRICT1022
            && FillsMetadata(mapping.Metadata)
            && new HasReadableMembers(mapping)
                .Holds()
    )
{
    /// <summary>Whether the table has the columns that the statement fills, and the document takes none of them back.</summary>
    // Marten answers null for a member that the document does not name.
#pragma warning disable STRICT1016
    private static bool FillsMetadata(DocumentMetadataCollection metadata) =>
        metadata is
        {
            Version: { Enabled: true, Member: null },
            DotNetType.Enabled: true,
            LastModified.Enabled: true,
            DocumentType.Member: null,
            TenantId.Member: null,
            CreatedAt.Enabled: false,
            CausationId.Enabled: false,
            CorrelationId.Enabled: false,
            LastModifiedBy.Enabled: false,
            Headers.Enabled: false
        };
#pragma warning restore STRICT1016
}
