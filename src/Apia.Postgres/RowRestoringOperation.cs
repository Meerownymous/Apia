using System.Data.Common;
using Marten.Internal;
using Marten.Internal.Operations;
using Marten.Schema;
using Marten.Storage;
using Weasel.Postgresql;

namespace Apia.Postgres;

/// <summary>
/// An operation that restores the soft deleted documents among these ids, for the tenant of the session.
/// </summary>
public sealed class RowRestoringOperation(IDocumentType mapping, Guid[] ids) : IStorageOperation
{
    // Marten's interface asks for the document type whose table is restored.
    public Type DocumentType => mapping.DocumentType;

    public void ConfigureCommand(ICommandBuilder builder, IMartenSession session)
    {
        // Written like this, the condition does not use the index of the deletion mark, which would read every deleted
        // row.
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
        // The statement gives one row, and Marten skips it by itself.
    }

    public Task PostprocessAsync(DbDataReader reader, IList<Exception> exceptions, CancellationToken token) =>
        Task.CompletedTask;

    public OperationRole Role() => OperationRole.Other;

    /// <summary>
    /// The start of the statement that leaves only the saved row under its id, not marked as deleted.
    /// </summary>
    private static string Restoration(IDocumentType mapping) =>
        // If deleted rows have a partition of their own, a save adds a second row, so the deleted one is removed.
        IsPartitionedByDeletion(mapping)
            ? $"delete from {mapping.TableName.QualifiedName} d"
            : $"update {mapping.TableName.QualifiedName} d set {mapping.Metadata.IsSoftDeleted.Name} = false, "
                + $"{mapping.Metadata.SoftDeletedAt.Name} = null";

    /// <summary>Whether the table keeps its deleted rows in a partition of their own.</summary>
    private static bool IsPartitionedByDeletion(IDocumentType mapping) =>
        // Only the class of Marten's mapping tells whether there are partitions.
#pragma warning disable STRICT1022
        mapping is DocumentMapping { Partitioning: { } partitioning }
#pragma warning restore STRICT1022
            && partitioning.Columns.Contains(mapping.Metadata.IsSoftDeleted.Name);
}
