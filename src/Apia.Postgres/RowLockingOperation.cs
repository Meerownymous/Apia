using System.Data.Common;
using Marten.Internal;
using Marten.Internal.Operations;
using Marten.Schema;
using Weasel.Postgresql;

namespace Apia.Postgres;

/// <summary>A lock on every stored row among the ids of one table, taken in the order Postgres sorts ids in.</summary>
// Queued as plain SQL, the lock would leave its row to the next operation, which reads it as its own answer.
public sealed class RowLockingOperation(IDocumentType mapping, Guid[] ids) : IStorageOperation
{
    // Marten's interface asks for the property; it names the entities whose table is locked.
    public Type DocumentType => mapping.DocumentType;

    public void ConfigureCommand(ICommandBuilder builder, IMartenSession session)
    {
        builder.Append($"select count(*) from (select d.id from {mapping.TableName.QualifiedName} d where d.id = any(");
        builder.AppendParameter(ids);
        builder.Append(") order by d.id for update) locked");
    }

    public void Postprocess(DbDataReader reader, IList<Exception> exceptions)
    {
        // The statement answers with one row, which Marten steps past by itself.
    }

    public Task PostprocessAsync(DbDataReader reader, IList<Exception> exceptions, CancellationToken token) =>
        Task.CompletedTask;

    public OperationRole Role() => OperationRole.Other;
}
