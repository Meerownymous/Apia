using System.Data.Common;
using Marten.Internal;
using Marten.Internal.Operations;
using Marten.Schema;
using Marten.Storage;
using Weasel.Postgresql;

namespace Apia.Postgres;

/// <summary>
/// The restoration of every soft deleted row among the ids of one table and the session's tenant, save where a live row
/// has the id.
/// </summary>
public sealed class RowRestoringOperation(IDocumentType mapping, Guid[] ids) : IStorageOperation
{
    // Marten's interface asks for the property. Where foreign keys sort a batch, it keeps the restoration behind the
    // writes of the tables this one refers to.
    public Type DocumentType => mapping.DocumentType;

    public void ConfigureCommand(ICommandBuilder builder, IMartenSession session)
    {
        var deleted = mapping.Metadata.IsSoftDeleted.Name;
        var tenant = mapping.Metadata.TenantId.Name;
        var isTenanted = mapping.TenancyStyle == TenancyStyle.Conjoined;
        builder.Append(
            $"with restored as (update {mapping.TableName.QualifiedName} d set {deleted} = false, "
            + $"{mapping.Metadata.SoftDeletedAt.Name} = null where d.{deleted} = true and d.id = any("
        );
        builder.AppendParameter(ids);
        // A table partitioned by its deletions may hold a live row and a deleted one under one id.
        builder.Append(
            $") and not exists (select 1 from {mapping.TableName.QualifiedName} live "
            + $"where live.id = d.id and live.{deleted} = false{(isTenanted ? $" and live.{tenant} = d.{tenant}" : string.Empty)})"
        );
        if (isTenanted)
        {
            builder.Append($" and d.{tenant} = ");
            builder.AppendParameter(session.TenantId);
        }
        builder.Append(" returning d.id) select count(*) from restored");
    }

    public void Postprocess(DbDataReader reader, IList<Exception> exceptions)
    {
        // The statement answers with one row, which Marten steps past by itself.
    }

    public Task PostprocessAsync(DbDataReader reader, IList<Exception> exceptions, CancellationToken token) =>
        Task.CompletedTask;

    public OperationRole Role() => OperationRole.Other;
}
