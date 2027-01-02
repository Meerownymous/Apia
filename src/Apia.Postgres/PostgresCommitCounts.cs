using Marten;
using Apia.Memory.Branch.Counts;

namespace Apia.Postgres;

/// <summary>Commit counts that are read and raised in one Postgres session.</summary>
public sealed class PostgresCommitCounts(IDocumentSession session, ISessionCounts counts) : ICommitCounts
{
    public Task<long> Count<T>() => counts.Count<T>(session);

    public Task Raise<T>()
    {
        counts.Raise<T>(session);
        return Task.CompletedTask;
    }
}
