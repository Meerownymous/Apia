using System.Data.Common;
using Marten.Internal;
using Marten.Internal.Operations;
using Marten.Schema;
using Marten.Storage;
using Weasel.Postgresql;

namespace Apia.Postgres;

/// <summary>
/// Documents of one table, upserted in one statement that also takes away the mark of a soft deletion.
/// </summary>
// Marten's own upsert function leaves that mark, and reads each row back, for which Postgres refuses commits beside it.
public sealed class RestoringUpsertOperation(IDocumentType mapping, string[] documents, string[] kinds, string[] aliases, Guid[] ids)
    : IStorageOperation
{
    // Marten's interface asks for the property; it names the entities whose table is written.
    public Type DocumentType => mapping.DocumentType;

    public void ConfigureCommand(ICommandBuilder builder, IMartenSession session)
    {
        var columns = Columns(mapping);
        var keys = Keys(mapping);
        builder.Append(
            $"insert into {mapping.TableName.QualifiedName} ({string.Join(", ", keys.Concat(columns.Select(column => column.Name)))}) "
            + "select d.id, "
        );
        if (mapping.TenancyStyle == TenancyStyle.Conjoined)
        {
            builder.AppendParameter(session.TenantId);
            builder.Append(", ");
        }
        builder.Append($"{string.Join(", ", columns.Select(column => column.Value))} from unnest(");
        builder.AppendParameter(documents);
        builder.Append("::jsonb[], ");
        builder.AppendParameter(kinds);
        builder.Append("::varchar[], ");
        builder.AppendParameter(aliases);
        builder.Append("::varchar[], ");
        builder.AppendParameter(ids);
        builder.Append("::uuid[], ");
        builder.AppendParameter(
            ids.Select(_ => Guid.NewGuid())
                .ToArray()
        );
        builder.Append(
            $"::uuid[]) as d(data, kind, alias, id, version) on conflict ({string.Join(", ", keys)}) do update set "
            + string.Join(
                ", ",
                columns.Select(column => $"{column.Name} = excluded.{column.Name}")
            )
            // Marten steps past one answer for each of its operations, so the statement gives one.
            + " returning 1"
        );
    }

    public void Postprocess(DbDataReader reader, IList<Exception> exceptions)
    {
        // The statement answers with a row for each document, which Marten steps past by itself.
    }

    public Task PostprocessAsync(DbDataReader reader, IList<Exception> exceptions, CancellationToken token) =>
        Task.CompletedTask;

    // Marten sorts a batch over tables that refer to each other by the tables its upserts write.
    public OperationRole Role() => OperationRole.Upsert;

    /// <summary>The columns that tell one row from another.</summary>
    private static string[] Keys(IDocumentType mapping) =>
        mapping.TenancyStyle == TenancyStyle.Conjoined
            ? ["id", mapping.Metadata.TenantId.Name]
            : ["id"];

    /// <summary>Each further column and the value it takes from a document.</summary>
    private static (string Name, string Value)[] Columns(IDocumentType mapping) =>
        [
            ("data", "d.data"),
            (mapping.Metadata.DotNetType.Name, "d.kind"),
            (mapping.Metadata.Version.Name, "d.version"),
            (mapping.Metadata.LastModified.Name, "transaction_timestamp()"),
            (mapping.Metadata.IsSoftDeleted.Name, "false"),
            (mapping.Metadata.SoftDeletedAt.Name, "null::timestamptz"),
            .. mapping.IsHierarchy() ? [(mapping.Metadata.DocumentType.Name, "d.alias")] : Array.Empty<(string, string)>(),
            .. new MemberColumns(mapping)
                .Select(column => ($"\"{column.Name}\"", column.Value))
        ];
}
