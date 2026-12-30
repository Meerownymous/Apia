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
// It doesn't read or write anything. Marten asks the operation itself to translate its failure, and there is no other way
// to do it.
#pragma warning disable SNIP1002_InterfaceCount
public sealed class DeadlockTransformOperation : IStorageOperation, IExceptionTransform
#pragma warning restore SNIP1002_InterfaceCount
{
    public Type DocumentType =>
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
        !new ExceptionChain(exception)
            .OfType<DBConcurrencyException>()
            .Any()
            && new ExceptionChain(exception)
                .OfType<PostgresException>()
                .Any(failure => failure.SqlState == PostgresErrorCodes.DeadlockDetected);
}
