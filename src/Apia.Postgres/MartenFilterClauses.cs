using Apia.Memory.Store;
using Marten.Schema;

namespace Apia.Postgres;

/// <summary>The SQL clauses that leave out the same rows as Marten's own queries.</summary>
// These are soft deleted documents and those of other subclasses. The clauses expect the table under the name <c>d</c>.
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
    /// <summary>The clause that leaves out soft deleted documents, or none if Marten deletes the rows.</summary>
    private static string[] UndeletedRowClauses(IDocumentType mapping) =>
        new KeepsDeletedRows(mapping)
            .Holds()
                ? [$" and d.{mapping.Metadata.IsSoftDeleted.Name} = false"]
                : [];
}
