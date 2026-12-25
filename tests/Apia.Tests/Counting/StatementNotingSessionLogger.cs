using Marten;
using Marten.Services;
using Npgsql;

namespace Apia.Tests.Counting;

/// <summary>A logger of one Marten session that notes every statement.</summary>
// Each statement of a batch is noted on its own.
public sealed class StatementNotingSessionLogger(List<string> statements) : IMartenSessionLogger
{
    public void LogSuccess(NpgsqlCommand command) => statements.Add(command.CommandText);

    public void LogFailure(NpgsqlCommand command, Exception exception) => statements.Add(command.CommandText);

    public void LogSuccess(NpgsqlBatch batch) =>
        statements.AddRange(
            batch.BatchCommands.Select<NpgsqlBatchCommand, string>(sent => sent.CommandText)
        );

    public void LogFailure(NpgsqlBatch batch, Exception exception) =>
        statements.AddRange(
            batch.BatchCommands.Select<NpgsqlBatchCommand, string>(sent => sent.CommandText)
        );

    public void LogFailure(Exception exception, string message) => statements.Add(message);

    public void RecordSavedChanges(IDocumentSession session, IChangeSet commit)
    {
    }

    public void OnBeforeExecute(NpgsqlCommand command)
    {
    }

    public void OnBeforeExecute(NpgsqlBatch batch)
    {
    }
}
