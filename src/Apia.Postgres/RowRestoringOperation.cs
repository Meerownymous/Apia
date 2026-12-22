using System.Data.Common;
using Marten.Internal;
using Marten.Internal.Operations;
using Marten.Schema;
using Marten.Storage;
using Weasel.Postgresql;

namespace Apia.Postgres;

/// <summary>
/// The restoration of every soft deleted row among the ids of one table and the session's tenant, except where a live
/// row has the id.
/// </summary>
public sealed class RowRestoringOperation(IDocumentType mapping, Guid[] ids) : IStorageOperation
{
    // Marten's interface asks for the property; it names the entities whose table is restored.
    public Type DocumentType => mapping.DocumentType;

    public void ConfigureCommand(ICommandBuilder builder, IMartenSession session)
    {
        var deleted = mapping.Metadata.IsSoftDeleted.Name;
        // The rows are found and locked through the key, in id order. The index of the deletions would read, and in effect
        // lock, every deleted row.
        builder.Append(
            $"with stored as materialized (select d.id, d.{deleted} as deleted from {mapping.TableName.QualifiedName} d "
            + "where d.id = any("
        );
        builder.AppendParameter(ids);
        builder.Append(")");
        ConfineToTenant(builder, session);
        // A table partitioned by its deletions may hold a live row and a deleted one under one id.
        builder.Append(
            $" order by d.id for update), restored as (update {mapping.TableName.QualifiedName} d set {deleted} = false, "
            + $"{mapping.Metadata.SoftDeletedAt.Name} = null from stored where d.id = stored.id and stored.deleted "
            + "and not exists (select 1 from stored live where live.id = stored.id and not live.deleted)"
        );
        ConfineToTenant(builder, session);
        builder.Append(" returning d.id) select count(*) from restored");
    }

    public void Postprocess(DbDataReader reader, IList<Exception> exceptions)
    {
        // The statement answers with one row, which Marten steps past by itself.
    }

    public Task PostprocessAsync(DbDataReader reader, IList<Exception> exceptions, CancellationToken token) =>
        Task.CompletedTask;

    public OperationRole Role() => OperationRole.Other;

    /// <summary>Confines the statement to the session's tenant, where the documents are held per tenant.</summary>
    private void ConfineToTenant(ICommandBuilder builder, IMartenSession session)
    {
        if (mapping.TenancyStyle == TenancyStyle.Conjoined)
        {
            builder.Append($" and d.{mapping.Metadata.TenantId.Name} = ");
            builder.AppendParameter(session.TenantId);
        }
    }
}
