using Marten;
using Marten.Services;
using Npgsql;

namespace Apia.Tests.Counting;

/// <summary>
/// The logger of one Marten session, writing each command and each batch it executes into the given
/// list as a single entry, because each of them is one round trip.
/// </summary>
public sealed class RecordedSessionCommands(List<string> executed) : IMartenSessionLogger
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
