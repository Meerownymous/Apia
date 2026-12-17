using Marten;
using Apia.Memory.Branch.Counts;

namespace Apia.Postgres;

/// <summary>The commit counts of the given table, read and raised through the session.</summary>
public sealed class PostgresCommitCounts(IDocumentSession session, ICountTable table) : ICommitCounts
{
    public Task<long> Count<T>() => table.Count<T>(session);

    public Task Raise(IReadOnlyCollection<Type> entities)
    {
        table.Raise(session, entities);
        return Task.CompletedTask;
    }
}
