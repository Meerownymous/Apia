using System.Data.Common;
using System.Reflection;
using System.Runtime.CompilerServices;
using JasperFx.Core.Reflection;
using Marten.Internal;
using Marten.Internal.Operations;
using Marten.Linq.Members;
using Marten.Schema;
using Marten.Storage;
using NpgsqlTypes;
using Weasel.Postgresql;

namespace Apia.Postgres;

/// <summary>Operation that inserts or updates many entities of one table in one statement.</summary>
// Soft deleted entities among them become visible again.
public sealed class DirectUpsertOperation(IDocumentType mapping, object[] entities, Guid[] ids) : IStorageOperation
{
    // Marten's interface asks for the document type whose table is written.
    public Type DocumentType => mapping.DocumentType;

    public void ConfigureCommand(ICommandBuilder builder, IMartenSession session)
    {
        var columns = Columns(mapping);
        var keys = Keys(mapping);
        // Marten's own upsert function does not restore soft deleted documents. It also reads each row back, for which
        // Postgres refuses commits that run at the same time.
        builder.Append(
            $"insert into {mapping.TableName.QualifiedName} "
            + $"({string.Join(", ", columns.Select(column => column.Name))}{TenantColumn(mapping)}) "
            + $"select {string.Join(", ", columns.Select(column => column.Value))}"
        );
        if (mapping.TenancyStyle == TenancyStyle.Conjoined)
        {
            builder.Append(", ");
            builder.AppendParameter(session.TenantId);
        }
        AppendEntities(builder, session);
        builder.Append(
            $" on conflict ({string.Join(", ", keys)}) do update set "
            + string.Join(
                ", ",
                columns.Where(column => !keys.Contains(column.Name))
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

    // If tables refer to each other, Marten sorts a batch by the tables that its upserts write.
    public OperationRole Role() => OperationRole.Upsert;

    /// <summary>Appends the entities as rows named <c>d</c>, one array per column.</summary>
    private void AppendEntities(ICommandBuilder builder, IMartenSession session)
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
            entities.Select(Alias)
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
                Values(field, entities),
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

    /// <summary>Class name Marten stores for the entity, or empty if .NET gives it none.</summary>
    // Marten stores the class of each document.
#pragma warning disable STRICT1022
    private static string ClassName(object entity) => $"{entity.GetType().FullName}";

    /// <summary>Name of the entity's class in its hierarchy, or empty if the table has only one class.</summary>
    private string Alias(object entity) =>
        mapping.IsHierarchy()
            ? mapping.AliasFor(entity.GetType())
            : string.Empty;
#pragma warning restore STRICT1022

    /// <summary>Column value of each entity, read from the entity itself.</summary>
    private static Array Values(DuplicatedField field, object[] entities)
    {
        // Marten gives the type of the member without its question mark, but one of these entities may have no value.
        var values = Array.CreateInstance(
            field.MemberType.IsValueType ? typeof(Nullable<>).MakeGenericType(field.MemberType) : field.MemberType,
            entities.Length
        );
        foreach (var (index, entity) in entities.Index())
            foreach (var value in Values(field, entity))
                values.SetValue(value, index);
        return values;
    }

    /// <summary>Value of the entity for the column, or none for an empty one.</summary>
    private static object[] Values(DuplicatedField field, object entity) =>
        field.Members.Aggregate(
            new[] { entity },
            (holders, member) => holders is [var holder] ? Read(holder, member) : []
        ) is [var value]
            ? [value]
            : Missing(field);

    /// <summary>Value of the member, or none if it is missing or the object's class does not have it.</summary>
    // Only reflection reads a member known at run time, and its class tells a property from a field.
#pragma warning disable STRICT1018, STRICT1021, STRICT1022
    private static object[] Read(object holder, MemberInfo member) =>
        member.DeclaringType is { } declaring
            && declaring.IsInstanceOfType(holder)
            && (member is PropertyInfo property ? property.GetValue(holder) : ((FieldInfo)member).GetValue(holder)) is { } value
            ? [value]
            : [];

    /// <summary>Value Marten writes for an entity without the member, or none for an empty column.</summary>
    private static object[] Missing(DuplicatedField field) =>
        field.Members.Length == 1 && field.Members[0].GetRawMemberType() is { IsValueType: true } kind && !kind.IsNullable()
            ? [
                RuntimeHelpers.GetUninitializedObject(kind)
            ]
            : [];
#pragma warning restore STRICT1018, STRICT1021, STRICT1022

    /// <summary>Tenant column, or empty if the documents belong to no tenant.</summary>
    private static string TenantColumn(IDocumentType mapping) =>
        mapping.TenancyStyle == TenancyStyle.Conjoined
            ? $", \"{mapping.Metadata.TenantId.Name}\""
            : string.Empty;

    /// <summary>Columns of the primary key, including those that partition the table.</summary>
    private static HashSet<string> Keys(IDocumentType mapping) =>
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

    /// <summary>Each column with the value it takes from a row <c>d</c>.</summary>
    private static (string Name, string Value)[] Columns(IDocumentType mapping) =>
        [
            .. MartenColumns(mapping)
                .Concat(
                    mapping.DuplicatedFields.Select((field, index) => (field.ColumnName.ToLowerInvariant(), $"d.m{index}"))
                ).Select(column => ($"\"{column.Item1}\"", column.Item2))
        ];

    /// <summary>Columns Marten keeps besides the members of the entity.</summary>
    private static IEnumerable<(string, string)> MartenColumns(IDocumentType mapping) =>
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
