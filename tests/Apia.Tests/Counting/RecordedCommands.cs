using Marten;

namespace Apia.Tests.Counting;

/// <summary>
/// A Marten logger handing every session a logger that writes the commands it executes into the given
/// list. One entry is one round trip to the database, which is what a test counts when it holds a
/// commit to a cost that does not grow with the ids its branch read.
/// </summary>
public sealed class RecordedCommands(List<string> executed) : IMartenLogger
{
    public IMartenSessionLogger StartSession(IQuerySession session) => new RecordedSessionCommands(executed);

    public void SchemaChange(string sql) => executed.Add($"schema: {sql}");
}
