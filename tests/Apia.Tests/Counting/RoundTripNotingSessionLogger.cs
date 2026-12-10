using Marten;
using Marten.Services;
using Npgsql;

namespace Apia.Tests.Counting;

/// <summary>The logger of one Marten session, noting every round trip, a command and a batch each as one.</summary>
public sealed class RoundTripNotingSessionLogger(List<string> executed) : IMartenSessionLogger
{
    public void LogSuccess(NpgsqlCommand command) => executed.Add(command.CommandText);

    public void LogFailure(NpgsqlCommand command, Exception thrown) => executed.Add(command.CommandText);

    public void LogSuccess(NpgsqlBatch batch) => executed.Add($"batch of {batch.BatchCommands.Count}");

    public void LogFailure(NpgsqlBatch batch, Exception thrown) => executed.Add($"batch of {batch.BatchCommands.Count}");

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
