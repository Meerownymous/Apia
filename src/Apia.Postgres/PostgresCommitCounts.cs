using Marten;
using Apia.Memory.Branch.Counts;

namespace Apia.Postgres;

/// <summary>The commit counts in the given table, read and raised through one session.</summary>
public sealed class PostgresCommitCounts(IDocumentSession session, ICountTable table) : ICommitCounts
{
    public Task<long> Count<T>() => table.Count<T>(session);

    public Task Raise<T>()
    {
        table.Raise<T>(session);
        return Task.CompletedTask;
    }
}
