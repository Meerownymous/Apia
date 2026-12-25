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

/// <summary>An operation that commits the transaction of its batch, unless a read has moved.</summary>
// Marten asks the operations of a failed batch to translate the failure, so this one class has both interfaces.
#pragma warning disable STRICT1002
public sealed class BatchCommittingTransformOperation : IStorageOperation, IExceptionTransform
#pragma warning restore STRICT1002
{
    // ReadVerifyingOperation sets this to yes if a read has moved.
    private const string MOVED_READ_SETTING = "apia.moved_read";

    private IList<Exception> refusals = [];

    // Marten's interface asks for a document type. StorageFeatures stands for an operation that has none.
    public Type DocumentType => typeof(StorageFeatures);

    public void ConfigureCommand(ICommandBuilder builder, IMartenSession session)
    {
        // With this row, Marten passes on the refusals of the batch, before the failure that they cause.
        builder.Append("select 1");
        builder.StartNewCommand();
        // SQL can refuse inside an expression only by an error such as a division by zero. Postgres then skips the
        // commit after it.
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
        // Marten sends a batch again if its failure comes from Npgsql or from Marten's own wrapper. The second try
        // would then run outside a transaction, so the failure is translated.
        transformed = Refuses(original)
            ? new DBConcurrencyException(
                "Postgres refused this commit.",
                new AggregateException(
                    refusals.Append(original)
                )
            )
            : new InvalidOperationException($"Postgres failed this commit: {original.Message}", original);
        // .NET tells failures apart by their class alone, and Marten passes this one on.
#pragma warning disable STRICT1022
        return original is NpgsqlException or MartenCommandException;
#pragma warning restore STRICT1022
    }

    /// <summary>
    /// Whether another commit caused the failure, through a moved read, a serialization failure or a deadlock.
    /// </summary>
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
