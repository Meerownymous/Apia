using System.Data.Common;
using Marten.Internal;
using Marten.Internal.Operations;
using Marten.Schema;
using Marten.Storage;
using NpgsqlTypes;
using Weasel.Postgresql;

namespace Apia.Postgres;

/// <summary>Operation that inserts or updates many entities of one table in one statement.</summary>
// Soft deleted entities among them become visible again.
public sealed class DirectUpsertOperation(IDocumentType mapping, IColumnValues columnValues, object[] entities, Guid[] ids) : IStorageOperation
{
    public Type DocumentType =>
        // Marten's interface asks for the document type whose table is written.
        mapping.DocumentType;

    public void ConfigureCommand(ICommandBuilder builder, IMartenSession session)
    {
        var writtenColumns = ColumnsWithRowValues(mapping);
        var keys = PrimaryKeyColumns(mapping);
        // Marten's own upsert function does not restore soft deleted documents. It also reads each row back, for which
        // Postgres refuses commits that run at the same time.
        builder.Append(
            $"insert into {mapping.TableName.QualifiedName} "
            + $"({string.Join(", ", writtenColumns.Select(column => column.Name))}{TenantColumnOrEmpty(mapping)}) "
            + $"select {string.Join(", ", writtenColumns.Select(column => column.Value))}"
        );
        if (mapping.TenancyStyle == TenancyStyle.Conjoined)
        {
            builder.Append(", ");
            builder.AppendParameter(session.TenantId);
        }
        AppendEntityRows(builder, session);
        builder.Append(
            $" on conflict ({string.Join(", ", keys)}) do update set "
            + string.Join(
                ", ",
                writtenColumns.Where(column => !keys.Contains(column.Name))
                    .Select(column => $"{column.Name} = excluded.{column.Name}")
            )
            // Marten expects one result from each of its operations, so the statement gives one.
            + " returning 1"
        );
    }

    public void Postprocess(DbDataReader reader, IList<Exception> exceptions)
    {
        // The statement gives a row for each entity, and Marten skips them by itself.
    }

    public Task PostprocessAsync(DbDataReader reader, IList<Exception> exceptions, CancellationToken token) =>
        Task.CompletedTask;

    public OperationRole Role() =>
        // If tables refer to each other, Marten sorts a batch by the tables that its upserts write.
        OperationRole.Upsert;

    private void AppendEntityRows(ICommandBuilder builder, IMartenSession session)
    {
        builder.Append(" from unnest(");
        builder.AppendParameter(
            entities.Select(entity => session.Serializer.ToJson(entity))
                .ToArray()
        );
        builder.Append("::jsonb[], ");
        builder.AppendParameter(
            entities.Select(ClassName)
                .ToArray()
        );
        builder.Append("::varchar[], ");
        builder.AppendParameter(
            entities.Select(ClassAliasOrEmpty)
                .ToArray()
        );
        builder.Append("::varchar[], ");
        builder.AppendParameter(ids);
        builder.Append("::uuid[], ");
        builder.AppendParameter(
            ids.Select(_ => Guid.NewGuid())
                .ToArray()
        );
        builder.Append("::uuid[]");
        foreach (var field in mapping.DuplicatedFields)
        {
            builder.Append(", ");
            builder.AppendParameter<object>(
                columnValues.Values(field, entities),
                NpgsqlDbType.Array | field.DbType
            );
        }
        builder.Append(
            ") as d(data, kind, alias, id, version"
            + string.Concat(
                mapping.DuplicatedFields.Select((_, index) => $", m{index}")
            )
            + ")"
        );
    }

#pragma warning disable STRICT1022
    private static string ClassName(object entity) =>
        // Marten stores the class of each document. .NET has no name for some classes, and the text is empty then.
        $"{entity.GetType().FullName}";

    private string ClassAliasOrEmpty(object entity) =>
        mapping.IsHierarchy()
            ? mapping.AliasFor(entity.GetType())
            : string.Empty;
#pragma warning restore STRICT1022

    private static string TenantColumnOrEmpty(IDocumentType mapping) =>
        mapping.TenancyStyle == TenancyStyle.Conjoined
            ? $", \"{mapping.Metadata.TenantId.Name}\""
            : string.Empty;

    private static HashSet<string> PrimaryKeyColumns(IDocumentType mapping) =>
        [
            "\"id\"",
            .. mapping.TenancyStyle == TenancyStyle.Conjoined ? [$"\"{mapping.Metadata.TenantId.Name}\""] : Array.Empty<string>(),
            // Only the class of Marten's mapping tells whether there are partitions.
#pragma warning disable STRICT1022
            .. mapping is DocumentMapping { Partitioning: { } partitioning }
#pragma warning restore STRICT1022
                ? partitioning.Columns.Select(column => $"\"{column}\"")
                : []
        ];

    private static (string Name, string Value)[] ColumnsWithRowValues(IDocumentType mapping) =>
        [
            .. MartensOwnColumns(mapping)
                .Concat(
                    mapping.DuplicatedFields.Select((field, index) => (field.ColumnName.ToLowerInvariant(), $"d.m{index}"))
                ).Select(column => ($"\"{column.Item1}\"", column.Item2))
        ];

    private static IEnumerable<(string, string)> MartensOwnColumns(IDocumentType mapping) =>
        [
            ("id", "d.id"),
            ("data", "d.data"),
            (mapping.Metadata.DotNetType.Name, "d.kind"),
            (mapping.Metadata.Version.Name, "d.version"),
            (mapping.Metadata.LastModified.Name, "transaction_timestamp()"),
            .. mapping.IsHierarchy()
                ? [(mapping.Metadata.DocumentType.Name, "d.alias")]
                : Array.Empty<(string, string)>(),
            .. new KeepsDeletedRows(mapping)
                .Holds()
                    ? [(mapping.Metadata.IsSoftDeleted.Name, "false"), (mapping.Metadata.SoftDeletedAt.Name, "null::timestamptz")]
                    : Array.Empty<(string, string)>()
        ];
}
