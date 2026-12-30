using System.Data.Common;
using Marten.Internal;
using Marten.Internal.Operations;
using Marten.Schema;
using Weasel.Postgresql;

namespace Apia.Postgres;

/// <summary>Operation that locks the stored rows with these ids, in the order in which Postgres sorts ids.</summary>
public sealed class RowLockingOperation(IDocumentType mapping, Guid[] ids) : IStorageOperation
{
    public Type DocumentType =>
        mapping.DocumentType;

    public void ConfigureCommand(ICommandBuilder builder, IMartenSession session)
    {
        builder.Append($"select count(*) from (select d.id from {mapping.TableName.QualifiedName} d where d.id = any(");
        builder.AppendParameter(ids);
        builder.Append(") order by d.id for update) locked");
    }

    public void Postprocess(DbDataReader reader, IList<Exception> exceptions)
    {
    }

    public Task PostprocessAsync(DbDataReader reader, IList<Exception> exceptions, CancellationToken token) =>
        Task.CompletedTask;

    public OperationRole Role() => OperationRole.Other;
}
