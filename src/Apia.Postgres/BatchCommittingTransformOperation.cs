using System.Data;
using System.Data.Common;
using JasperFx.Core.Exceptions;
using Marten.Exceptions;
using Marten.Internal;
using Marten.Internal.Operations;
using Marten.Storage;
using Npgsql;
using Weasel.Postgresql;

namespace Apia.Postgres;

/// <summary>
/// An operation that commits the transaction of its batch, unless a read the batch verifies has moved.
/// </summary>
// Marten asks the operations of a failed batch to translate the failure, so the one class carries both interfaces.
#pragma warning disable STRICT1002
public sealed class BatchCommittingTransformOperation : IStorageOperation, IExceptionTransform
#pragma warning restore STRICT1002
{
    // ReadVerifyingOperation gives the setting its yes where a read has moved.
    private const string MOVED_READ_SETTING = "apia.moved_read";

    private IList<Exception> refusals = [];

    // Marten's interface asks for the property; StorageFeatures stands there for an operation that is about no entity.
    public Type DocumentType => typeof(StorageFeatures);

    public void ConfigureCommand(ICommandBuilder builder, IMartenSession session)
    {
        // Marten hands the refusals of the batch over with this row, ahead of the failure that comes of them.
        builder.Append("select 1");
        builder.StartNewCommand();
        // A division by zero is a refusal that SQL states in an expression, and Postgres skips the commit behind it.
        builder.Append(
            $"select 1 / case current_setting('{MOVED_READ_SETTING}', true) when 'yes' then 0 else 1 end"
        );
        builder.StartNewCommand();
        builder.Append("commit");
    }

    public void Postprocess(DbDataReader reader, IList<Exception> exceptions) => refusals = exceptions;

    public Task PostprocessAsync(DbDataReader reader, IList<Exception> exceptions, CancellationToken token)
    {
        refusals = exceptions;
        return Task.CompletedTask;
    }

    public OperationRole Role() => OperationRole.Other;

    public bool TryTransform(Exception original, out Exception transformed)
    {
        // Marten sends a batch again whose failure is Npgsql's or its own wrapping of it. This one would then run outside
        // a transaction.
        transformed = Refuses(original)
            ? new DBConcurrencyException(
                "Postgres refused this commit.",
                new AggregateException(
                    refusals.Append(original)
                )
            )
            : new InvalidOperationException($"Postgres failed this commit: {original.Message}", original);
        // .NET tells failures apart by their class alone, and Marten hands this one over.
#pragma warning disable STRICT1022
        return original is NpgsqlException or MartenCommandException;
#pragma warning restore STRICT1022
    }

    /// <summary>Whether the failure comes of other commits: a moved read, a serialization failure or a deadlock.</summary>
    private bool Refuses(Exception failure) =>
        // .NET tells failures apart by their class alone, and no catch clause sees the ones they wrap.
#pragma warning disable STRICT1022
        refusals.Count > 0
            || failure is PostgresException
            {
                SqlState: PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected
            }
            || (failure.InnerException is { } inner && Refuses(inner));
#pragma warning restore STRICT1022
}
