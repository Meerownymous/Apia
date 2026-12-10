using Marten;

namespace Apia.Tests.Counting;

/// <summary>A Marten logger, noting every round trip of its sessions.</summary>
public sealed class RoundTripNotingLogger(List<string> statements) : IMartenLogger
{
    public IMartenSessionLogger StartSession(IQuerySession session) => new RoundTripNotingSessionLogger(statements);

    public void SchemaChange(string sql) => statements.Add($"schema: {sql}");
}
