using Marten;
using Marten.Services;
using Npgsql;

namespace Apia.Tests.Counting;

/// <summary>Logger of one Marten session that notes every round trip.</summary>
// A command counts as one round trip, and so does a whole batch.
public sealed class TripNotingSessionLogger(List<string> statements) : IMartenSessionLogger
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
