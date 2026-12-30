using Marten;

namespace Apia.Postgres;

/// <summary>Postgres table with a commit count for each kind of entity.</summary>
public interface ICountTable
{
    /// <summary>Creates the schema and the table if they are missing.</summary>
    // It uses its own connection.
    Task Create();

    /// <summary>Commit count for this kind of entity, or zero if the table is missing.</summary>
    Task<long> Count<T>(IDocumentSession session);

    /// <summary>Raises the commit count for this kind of entity by one when the session is saved.</summary>
    // Throws PostgresException with state UndefinedTable as long as the table is not known to exist.
    void Raise<T>(IDocumentSession session);
}
