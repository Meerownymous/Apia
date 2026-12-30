using Apia.Memory.Store;
using Marten.Schema;

namespace Apia.Postgres;

/// <summary>SQL clauses that leave out the same rows as Marten's own queries do.</summary>
// These rows are soft deleted documents and other subclasses. The clauses expect the table to have the name <c>d</c>.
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
    private static string[] UndeletedRowClauses(IDocumentType mapping) =>
        new KeepsDeletedRows(mapping)
            .Holds()
                ? [$" and d.{mapping.Metadata.IsSoftDeleted.Name} = false"]
                : [];
}
