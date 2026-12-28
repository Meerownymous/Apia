using System.Data;
using System.Data.Common;
using JasperFx.Core.Exceptions;
using Marten.Internal;
using Marten.Internal.Operations;
using Marten.Storage;
using Npgsql;
using Weasel.Postgresql;

namespace Apia.Postgres;

/// <summary>Operation that turns a deadlock of its batch into a <see cref="DBConcurrencyException"/>.</summary>
// It reads and writes nothing.
// Marten asks the operation itself to translate its failure, and offers no other way.
#pragma warning disable STRICT1002
public sealed class DeadlockTransformOperation : IStorageOperation, IExceptionTransform
#pragma warning restore STRICT1002
{
    public Type DocumentType =>
        // Marten's interface asks for a document type. StorageFeatures stands for an operation that has none.
        typeof(StorageFeatures);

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
        // A DBConcurrencyException is translated already.
        !new ExceptionChain(exception)
            .OfType<DBConcurrencyException>()
            .Any()
            && new ExceptionChain(exception)
                .OfType<PostgresException>()
                .Any(failure => failure.SqlState == PostgresErrorCodes.DeadlockDetected);
}
