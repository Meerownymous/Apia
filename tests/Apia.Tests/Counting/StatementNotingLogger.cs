using Marten;

namespace Apia.Tests.Counting;

/// <summary>A Marten logger that notes every statement of its sessions.</summary>
// Each statement of a batch is noted on its own.
public sealed class StatementNotingLogger(List<string> statements) : IMartenLogger
{
    public IMartenSessionLogger StartSession(IQuerySession session) => new StatementNotingSessionLogger(statements);

    public void SchemaChange(string sql) => statements.Add($"schema: {sql}");
}
