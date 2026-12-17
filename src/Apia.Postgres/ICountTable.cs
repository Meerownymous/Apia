using Marten;

namespace Apia.Postgres;

/// <summary>The table that keeps the commit count of each entity in a schema of Postgres.</summary>
public interface ICountTable
{
    /// <summary>Creates the schema and the table on a connection of their own, leaving standing ones as they are.</summary>
    Task Create();

    /// <summary>The commit count of the entity, read through the session; zero where the table is missing.</summary>
    Task<long> Count<T>(IDocumentSession session);

    /// <summary>Queues into the session a raise of the count of each given entity, once for each time it is named.</summary>
    void Raise(IDocumentSession session, IReadOnlyCollection<Type> entities);
}
