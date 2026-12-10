using Marten;
using Marten.Services;
using Npgsql;

namespace Apia.Tests.Counting;

/// <summary>The logger of one Marten session, noting every round trip, a command and a batch each as one.</summary>
public sealed class RoundTripNotingSessionLogger(List<string> statements) : IMartenSessionLogger
{
    public void LogSuccess(NpgsqlCommand command) => statements.Add(command.CommandText);

    public void LogFailure(NpgsqlCommand command, Exception exception) => statements.Add(command.CommandText);

    public void LogSuccess(NpgsqlBatch batch) => statements.Add($"batch of {batch.BatchCommands.Count}");

    public void LogFailure(NpgsqlBatch batch, Exception exception) => statements.Add($"batch of {batch.BatchCommands.Count}");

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
