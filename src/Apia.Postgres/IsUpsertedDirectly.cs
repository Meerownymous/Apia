using System.Reflection;
using Apia.Null;
using Marten.Schema;

namespace Apia.Postgres;

/// <summary>Whether a <see cref="DirectUpsertOperation"/> writes the same row for a document as Marten does.</summary>
public sealed class IsUpsertedDirectly(IDocumentType mapping)
    : FactEnvelope(() =>
        mapping is DocumentMapping { UseNumericRevisions: false, UseOptimisticConcurrency: false } document
            && !MaySplitDeletedRows(document)
            && HasOnlyUpsertedMetadata(mapping.Metadata)
            && mapping.DuplicatedFields.All(field =>
                !field.OnlyForSearching
                    && new IsKeptInColumn(field.Members[^1])
                        .Holds()
            )
    )
{
    private static bool MaySplitDeletedRows(DocumentMapping mapping) =>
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
            && !new[] { metadata.Version.Member, metadata.DocumentType.Member, metadata.TenantId.Member }
                .OfType<MemberInfo>()
                .Any();
}
