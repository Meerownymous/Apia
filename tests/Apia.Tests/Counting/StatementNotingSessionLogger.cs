using Marten;
using Marten.Services;
using Npgsql;

namespace Apia.Tests.Counting;

/// <summary>The logger of one Marten session, noting every statement, each of a batch on its own.</summary>
public sealed class StatementNotingSessionLogger(List<string> executed) : IMartenSessionLogger
{
    public void LogSuccess(NpgsqlCommand command) => executed.Add(command.CommandText);

    public void LogFailure(NpgsqlCommand command, Exception thrown) => executed.Add(command.CommandText);

    public void LogSuccess(NpgsqlBatch batch) =>
        executed.AddRange(
            batch.BatchCommands.Select<NpgsqlBatchCommand, string>(sent => sent.CommandText)
        );

    public void LogFailure(NpgsqlBatch batch, Exception thrown) =>
        executed.AddRange(
            batch.BatchCommands.Select<NpgsqlBatchCommand, string>(sent => sent.CommandText)
        );

    public void LogFailure(Exception thrown, string message) => executed.Add(message);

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
