using Marten;

namespace Apia.Tests.Counting;

/// <summary>A Marten logger recording every statement its sessions send, each of a batch on its own.</summary>
public sealed class RecordedStatements(List<string> executed) : IMartenLogger
{
    public IMartenSessionLogger StartSession(IQuerySession session) => new RecordedSessionStatements(executed);

    public void SchemaChange(string sql) => executed.Add($"schema: {sql}");
}
