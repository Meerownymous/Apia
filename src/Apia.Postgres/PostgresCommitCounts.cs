using Marten;
using Apia.Memory.Branch.Counts;

namespace Apia.Postgres;

/// <summary>Commit counts in a Postgres table, which are read and raised in one session.</summary>
public sealed class PostgresCommitCounts(IDocumentSession session, ICountTable table) : ICommitCounts
{
    public Task<long> Count<T>() => table.Count<T>(session);

    public Task Raise<T>()
    {
        table.Raise<T>(session);
        return Task.CompletedTask;
    }
}
