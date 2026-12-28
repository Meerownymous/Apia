using System.Reflection;
using Apia.Null;
using Marten.Schema;

namespace Apia.Postgres;

/// <summary>Whether a <see cref="DirectUpsertOperation"/> writes the same row for a document as Marten.</summary>
public sealed class IsUpsertedDirectly(IDocumentType mapping)
    : FactEnvelope(() =>
        // Only the class of Marten's mapping tells whether there are partitions and revisions.
        mapping is DocumentMapping { UseNumericRevisions: false, UseOptimisticConcurrency: false } document
            && !MaySplitDeletedRows(document)
            && HasOnlyUpsertedMetadata(mapping.Metadata)
            // Marten converts times, enums and collections in its own way.
            && mapping.DuplicatedFields.All(field =>
                !field.OnlyForSearching
                    && new IsKeptInColumn(field.Members[^1])
                        .Holds()
            )
    )
{
    private static bool MaySplitDeletedRows(DocumentMapping mapping) =>
        // Marten gives null for the partitions of a table that has none.
        new NullFallback<object, bool>(
            mapping.Partitioning,
            _ =>
                new KeepsDeletedRows(mapping)
                    .Holds(),
            () => false
        ).Value();

    private static bool HasOnlyUpsertedMetadata(DocumentMetadataCollection metadata) =>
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
