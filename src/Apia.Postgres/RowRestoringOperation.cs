using System.Data.Common;
using Marten.Internal;
using Marten.Internal.Operations;
using Marten.Schema;
using Marten.Storage;
using Weasel.Postgresql;

namespace Apia.Postgres;

/// <summary>
/// The restoration of every saved row among the ids of one table and the session's tenant, which takes its deletion away.
/// </summary>
public sealed class RowRestoringOperation(IDocumentType mapping, Guid[] ids) : IStorageOperation
{
    // Marten's interface asks for the property; it names the entities whose table is restored.
    public Type DocumentType => mapping.DocumentType;

    public void ConfigureCommand(ICommandBuilder builder, IMartenSession session)
    {
        // Compared this way, the mark keeps its own index out of the plan, which would read every deleted row.
        builder.Append(
            $"with restored as ({Restoration(mapping)} where d.{mapping.Metadata.IsSoftDeleted.Name} is distinct from false "
            + "and d.id = any("
        );
        builder.AppendParameter(ids);
        builder.Append(")");
        if (mapping.TenancyStyle == TenancyStyle.Conjoined)
        {
            builder.Append($" and d.{mapping.Metadata.TenantId.Name} = ");
            builder.AppendParameter(session.TenantId);
        }
        builder.Append(" returning 1) select count(*) from restored");
    }

    public void Postprocess(DbDataReader reader, IList<Exception> exceptions)
    {
        // The statement answers with one row, which Marten steps past by itself.
    }

    public Task PostprocessAsync(DbDataReader reader, IList<Exception> exceptions, CancellationToken token) =>
        Task.CompletedTask;

    public OperationRole Role() => OperationRole.Other;

    /// <summary>The change that leaves the saved row alone under its id, and live.</summary>
    private static string Restoration(IDocumentType mapping) =>
        // A table partitioned by its deletions takes a save as a second row, so the deleted one goes.
        IsPartitionedByDeletion(mapping)
            ? $"delete from {mapping.TableName.QualifiedName} d"
            : $"update {mapping.TableName.QualifiedName} d set {mapping.Metadata.IsSoftDeleted.Name} = false, "
                + $"{mapping.Metadata.SoftDeletedAt.Name} = null";

    /// <summary>Whether the table keeps its deleted rows in a partition of their own.</summary>
    private static bool IsPartitionedByDeletion(IDocumentType mapping) =>
        // Marten states its partitions on the class of its mapping alone.
#pragma warning disable STRICT1022
        mapping is DocumentMapping { Partitioning: { } partitioning }
#pragma warning restore STRICT1022
            && partitioning.Columns.Contains(mapping.Metadata.IsSoftDeleted.Name);
}
