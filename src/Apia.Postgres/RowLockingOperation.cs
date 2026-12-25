using System.Data.Common;
using Marten.Internal;
using Marten.Internal.Operations;
using Marten.Schema;
using Weasel.Postgresql;

namespace Apia.Postgres;

/// <summary>
/// An operation that locks the stored rows with these ids, in the order in which Postgres sorts them.
/// </summary>
// The lock gives a row. If it were queued as plain SQL, the next operation would read that row as its own result.
public sealed class RowLockingOperation(IDocumentType mapping, Guid[] ids) : IStorageOperation
{
    // Marten's interface asks for the document type whose table is locked.
    public Type DocumentType => mapping.DocumentType;

    public void ConfigureCommand(ICommandBuilder builder, IMartenSession session)
    {
        builder.Append($"select count(*) from (select d.id from {mapping.TableName.QualifiedName} d where d.id = any(");
        builder.AppendParameter(ids);
        builder.Append(") order by d.id for update) locked");
    }

    public void Postprocess(DbDataReader reader, IList<Exception> exceptions)
    {
        // The statement gives one row, and Marten skips it by itself.
    }

    public Task PostprocessAsync(DbDataReader reader, IList<Exception> exceptions, CancellationToken token) =>
        Task.CompletedTask;

    public OperationRole Role() => OperationRole.Other;
}
