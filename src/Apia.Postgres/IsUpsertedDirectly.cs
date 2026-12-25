using Marten.Schema;

namespace Apia.Postgres;

/// <summary>
/// The fact that a <see cref="DirectUpsertOperation"/> writes the same row for a document as Marten does.
/// </summary>
public sealed class IsUpsertedDirectly(IDocumentType mapping)
    : FactEnvelope(() =>
        // Only the class of Marten's mapping tells whether there are partitions and revisions.
#pragma warning disable STRICT1022
        mapping is DocumentMapping { UseNumericRevisions: false, UseOptimisticConcurrency: false } document
#pragma warning restore STRICT1022
            && !SplitsDeletedRows(document)
            && FillsMetadata(mapping.Metadata)
            // Marten converts times, enums and collections in its own way.
            && mapping.DuplicatedFields.All(field =>
                !field.OnlyForSearching
                    && new IsKeptInColumn(field.Members[^1])
                        .Holds()
            )
    )
{
    /// <summary>Whether a deleted row may be in another partition than the one that a save writes to.</summary>
    private static bool SplitsDeletedRows(DocumentMapping mapping) =>
        // Marten gives null for the partitions of a table that has none.
#pragma warning disable STRICT1016
        mapping.Partitioning != null
#pragma warning restore STRICT1016
            && new KeepsDeletedRows(mapping)
                .Holds();

    /// <summary>
    /// Whether the table has exactly the metadata columns that the statement fills, and no document member reads them.
    /// </summary>
    // Marten gives null for a member that the document does not have.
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
