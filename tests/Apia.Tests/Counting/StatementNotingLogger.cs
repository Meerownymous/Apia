using Marten;

namespace Apia.Tests.Counting;

/// <summary>A Marten logger, noting every statement of its sessions, each of a batch on its own.</summary>
public sealed class StatementNotingLogger(List<string> statements) : IMartenLogger
{
    public IMartenSessionLogger StartSession(IQuerySession session) => new StatementNotingSessionLogger(statements);

    public void SchemaChange(string sql) => statements.Add($"schema: {sql}");
}
