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

/// <summary>
/// Entities of one table, upserted in one statement that also restores the soft deleted ones among them.
/// </summary>
// Marten's own upsert function restores none, and reads each row back, for which Postgres refuses commits beside it.
public sealed class DirectUpsertOperation(IDocumentType mapping, object[] entities, Guid[] ids) : IStorageOperation
{
    // Marten's interface asks for the property; it names the entities whose table is written.
    public Type DocumentType => mapping.DocumentType;

    public void ConfigureCommand(ICommandBuilder builder, IMartenSession session)
    {
        var columns = Columns(mapping);
        var keys = Keys(mapping);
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
            // Marten steps past one answer for each of its operations, so the statement gives one.
            + " returning 1"
        );
    }

    public void Postprocess(DbDataReader reader, IList<Exception> exceptions)
    {
        // The statement answers with a row for each entity, which Marten steps past by itself.
    }

    public Task PostprocessAsync(DbDataReader reader, IList<Exception> exceptions, CancellationToken token) =>
        Task.CompletedTask;

    // Marten sorts a batch over tables that refer to each other by the tables its upserts write.
    public OperationRole Role() => OperationRole.Upsert;

    /// <summary>Appends the entities as the rows <c>d</c>, one array for each of their columns.</summary>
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

    /// <summary>The name Marten records for the class of the entity, empty where .NET gives it none.</summary>
    // Marten records the class of each document.
#pragma warning disable STRICT1022
    private static string ClassName(object entity) => $"{entity.GetType().FullName}";

    /// <summary>The name of the entity's class in its hierarchy, empty where the table holds one class.</summary>
    private string Alias(object entity) =>
        mapping.IsHierarchy()
            ? mapping.AliasFor(
                entity.GetType()
            )
            : string.Empty;
#pragma warning restore STRICT1022

    /// <summary>What each entity has in the member of a column, whatever its document says of it.</summary>
    private static Array Values(DuplicatedField field, object[] entities)
    {
        // Marten names the member without its question mark, and one of these entities may lack it.
        var values = Array.CreateInstance(
            field.MemberType.IsValueType ? typeof(Nullable<>).MakeGenericType(field.MemberType) : field.MemberType,
            entities.Length
        );
        foreach (var (index, entity) in entities.Index())
            values.SetValue(
                field.Members.Aggregate<MemberInfo, object?>(entity, Read) is { } value
                    ? value
                    : Missing(field),
                index
            );
        return values;
    }

    /// <summary>What the holder has in the member, nothing where it is of a class without it.</summary>
    // .NET reads a member known at run time through reflection alone, and tells a property from a field by its class.
#pragma warning disable STRICT1016, STRICT1018, STRICT1021, STRICT1022
    private static object? Read(object? holder, MemberInfo member) =>
        member switch
        {
            _ when member.DeclaringType?.IsInstanceOfType(holder) != true => null,
            PropertyInfo property => property.GetValue(holder),
            _ => ((FieldInfo)member).GetValue(holder)
        };

    /// <summary>What Marten fills where an entity lacks the member.</summary>
    private static object? Missing(DuplicatedField field) =>
        field.Members.Length == 1 && field.Members[0].GetRawMemberType() is { IsValueType: true } kind && !kind.IsNullable()
            ? RuntimeHelpers.GetUninitializedObject(kind)
            : null;
#pragma warning restore STRICT1016, STRICT1018, STRICT1021, STRICT1022

    /// <summary>The column of the tenant behind the others, empty for documents held once.</summary>
    private static string TenantColumn(IDocumentType mapping) =>
        mapping.TenancyStyle == TenancyStyle.Conjoined
            ? $", \"{mapping.Metadata.TenantId.Name}\""
            : string.Empty;

    /// <summary>The columns that tell one row from another, those that part the table among them.</summary>
    private static HashSet<string> Keys(IDocumentType mapping) =>
        [
            "\"id\"",
            .. mapping.TenancyStyle == TenancyStyle.Conjoined ? [$"\"{mapping.Metadata.TenantId.Name}\""] : Array.Empty<string>(),
            // Marten states its partitions on the class of its mapping alone.
#pragma warning disable STRICT1022
            .. mapping is DocumentMapping { Partitioning: { } partitioning }
#pragma warning restore STRICT1022
                ? partitioning.Columns.Select(column => $"\"{column}\"")
                : []
        ];

    /// <summary>Each column and what it takes from a row <c>d</c>.</summary>
    private static (string Name, string Value)[] Columns(IDocumentType mapping) =>
        [
            .. MartenColumns(mapping)
                .Concat(
                    mapping.DuplicatedFields.Select((field, index) => (field.ColumnName.ToLowerInvariant(), $"d.m{index}"))
                ).Select(column => ($"\"{column.Item1}\"", column.Item2))
        ];

    /// <summary>Each column that Marten keeps beside the members.</summary>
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
