using System.Reflection;
using Apia.Null;
using Marten.Schema;

namespace Apia.Postgres;

/// <summary>Whether a <see cref="DirectUpsertOperation"/> writes the same row for a document as Marten.</summary>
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
    /// <summary>Whether a deleted row may be in another partition than a saved one.</summary>
    private static bool SplitsDeletedRows(DocumentMapping mapping) =>
        // Marten gives null for the partitions of a table that has none.
        new NullFallback<object, bool>(
            mapping.Partitioning,
            _ =>
                new KeepsDeletedRows(mapping)
                    .Holds(),
            () => false
        ).Value();

    /// <summary>
    /// Whether the table has exactly the metadata columns an upsert fills, and no document member reads them.
    /// </summary>
    private static bool FillsMetadata(DocumentMetadataCollection metadata) =>
        metadata is
        {
            Version.Enabled: true,
            DotNetType.Enabled: true,
            LastModified.Enabled: true,
            CreatedAt.Enabled: false,
            CausationId.Enabled: false,
            CorrelationId.Enabled: false,
            LastModifiedBy.Enabled: false,
            Headers.Enabled: false
        }
            // Marten gives null for a member the document does not have.
            && !new[] { metadata.Version.Member, metadata.DocumentType.Member, metadata.TenantId.Member }
                .OfType<MemberInfo>()
                .Any();
}
