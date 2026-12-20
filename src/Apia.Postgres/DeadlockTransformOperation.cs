using System.Data;
using System.Data.Common;
using JasperFx.Core.Exceptions;
using Marten.Internal;
using Marten.Internal.Operations;
using Marten.Storage;
using Npgsql;
using Weasel.Postgresql;

namespace Apia.Postgres;

/// <summary>
/// An operation that reads and writes nothing; a deadlock of its batch comes out as a <see
/// cref="DBConcurrencyException"/>.
/// </summary>
// Marten asks the operations of a failed batch to translate the failure, so the one class carries both interfaces.
#pragma warning disable STRICT1002
public sealed class DeadlockTransformOperation : IStorageOperation, IExceptionTransform
#pragma warning restore STRICT1002
{
    // Marten's interface asks for the property; StorageFeatures stands there for an operation that is about no entity.
    public Type DocumentType => typeof(StorageFeatures);

    public void ConfigureCommand(ICommandBuilder builder, IMartenSession session) => builder.Append("select 1");

    public void Postprocess(DbDataReader reader, IList<Exception> exceptions)
    {
    }

    public Task PostprocessAsync(DbDataReader reader, IList<Exception> exceptions, CancellationToken token) =>
        Task.CompletedTask;

    public OperationRole Role() => OperationRole.Other;

    public bool TryTransform(Exception original, out Exception transformed)
    {
        transformed = new DBConcurrencyException("Postgres broke a deadlock by refusing this commit.", original);
        return IsDeadlock(original);
    }

    private static bool IsDeadlock(Exception exception) =>
        // .NET tells failures apart by their class alone, and no catch clause sees the ones they wrap.
#pragma warning disable STRICT1022
        exception is PostgresException { SqlState: PostgresErrorCodes.DeadlockDetected }
            || (exception is not DBConcurrencyException && exception.InnerException is { } inner && IsDeadlock(inner));
#pragma warning restore STRICT1022
}
