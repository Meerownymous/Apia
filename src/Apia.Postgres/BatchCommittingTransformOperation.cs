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

/// <summary>Operation that commits the transaction of its batch, unless a read has moved.</summary>
// Marten asks the operation itself to translate its failure, and there is no other way to do it.
#pragma warning disable SNIP1002_InterfaceCount
public sealed class BatchCommittingTransformOperation : IStorageOperation, IExceptionTransform
#pragma warning restore SNIP1002_InterfaceCount
{
    private const string MOVED_READ_SETTING = "apia.moved_read";

#pragma warning disable SNIP1030_MutableState
    private IList<Exception> refusals = [];
#pragma warning restore SNIP1030_MutableState

    public Type DocumentType =>
        typeof(StorageFeatures);

    public void ConfigureCommand(ICommandBuilder builder, IMartenSession session)
    {
        builder.Append("select 1");
        builder.StartNewCommand();
        FailCommitIfMoved(builder);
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
        transformed = IsRefusal(original)
            ? new DBConcurrencyException(
                "Postgres refused this commit.",
                new AggregateException(
                    refusals.Append(original)
                )
            )
            : new InvalidOperationException($"Postgres failed this commit: {original.Message}", original);
        return IsRetriedByMarten(original);
    }

    private static void FailCommitIfMoved(ICommandBuilder builder) =>
        builder.Append($"select 1 / case current_setting('{MOVED_READ_SETTING}', true) when 'yes' then 0 else 1 end");

    private static bool IsRetriedByMarten(Exception failure) => failure is NpgsqlException or MartenCommandException;

    private bool IsRefusal(Exception failure) =>
        refusals.Count > 0
            || new ExceptionChain(failure)
                .OfType<PostgresException>()
                .Any(reported => reported.SqlState is PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected);
}
