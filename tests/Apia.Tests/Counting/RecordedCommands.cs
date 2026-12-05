using Marten;

namespace Apia.Tests.Counting;

/// <summary>A Marten logger recording every command its sessions send, one entry per round trip.</summary>
public sealed class RecordedCommands(List<string> executed) : IMartenLogger
{
    public IMartenSessionLogger StartSession(IQuerySession session) => new RecordedSessionCommands(executed);

    public void SchemaChange(string sql) => executed.Add($"schema: {sql}");
}
