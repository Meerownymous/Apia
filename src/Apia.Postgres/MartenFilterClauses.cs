using Apia.Memory.Store;
using Marten.Schema;

namespace Apia.Postgres;

/// <summary>
/// The SQL clauses that leave out of a table <c>d</c> what Marten's own queries leave out: soft deleted documents and
/// those of sibling subclasses.
/// </summary>
public sealed class MartenFilterClauses(IDocumentType mapping, Type entity) : ReadOnlyCollectionEnvelope<string>(() =>
    UndeletedRowClauses(mapping)
        .Concat(
            mapping.SubClasses.Where(subclass => subclass.DocumentType == entity)
                .Select(subclass =>
                    $" and d.{mapping.Metadata.DocumentType.Name} in ('{string.Join("', '", subclass.Aliases)}')"
                )
        ).ToArray()
)
{
    /// <summary>The clause that leaves out soft deleted documents, none where Marten deletes for good.</summary>
    private static string[] UndeletedRowClauses(IDocumentType mapping) =>
        new KeepsDeletedRows(mapping)
            .Holds()
                ? [$" and d.{mapping.Metadata.IsSoftDeleted.Name} = false"]
                : [];
}
