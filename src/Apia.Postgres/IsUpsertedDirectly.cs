using Marten.Schema;

namespace Apia.Postgres;

/// <summary>
/// The fact that a <see cref="DirectUpsertOperation"/> writes the row of a document as Marten would.
/// </summary>
public sealed class IsUpsertedDirectly(IDocumentType mapping)
    : FactEnvelope(() =>
        // Marten states its partitions and revisions on the class of its mapping alone.
#pragma warning disable STRICT1022
        mapping is DocumentMapping { UseNumericRevisions: false, UseOptimisticConcurrency: false } document
#pragma warning restore STRICT1022
            && !SplitsDeletedRows(document)
            && FillsMetadata(mapping.Metadata)
            // Marten converts a time, an enum and a collection in ways of its own.
            && mapping.DuplicatedFields.All(field =>
                !field.OnlyForSearching
                    && new IsKeptInColumn(field.Members[^1])
                        .Holds()
            )
    )
{
    /// <summary>Whether a deleted row may stand in another partition than the one that a save writes.</summary>
    private static bool SplitsDeletedRows(DocumentMapping mapping) =>
        // Marten answers null for the partitions of a table that has none.
#pragma warning disable STRICT1016
        mapping.Partitioning != null
#pragma warning restore STRICT1016
            && new KeepsDeletedRows(mapping)
                .Holds();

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
