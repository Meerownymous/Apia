using Marten;

namespace Apia.Tests.Counting;

/// <summary>Marten logger that notes every statement of its sessions.</summary>
// Each statement in a batch is noted separately.
public sealed class StatementNotingLogger(List<string> statements) : IMartenLogger
{
    public IMartenSessionLogger StartSession(IQuerySession session) => new StatementNotingSessionLogger(statements);

    public void SchemaChange(string sql) => statements.Add($"schema: {sql}");
}
