using Marten;

namespace Apia.Postgres;

/// <summary>The table in Postgres that has the commit count of each kind of entity.</summary>
public interface ICountTable
{
    /// <summary>Creates the schema and the table, if they do not exist yet.</summary>
    // It uses a connection of its own.
    Task Create();

    /// <summary>The commit count of this kind of entity, or zero if the table is missing.</summary>
    Task<long> Count<T>(IDocumentSession session);

    /// <summary>Raises the commit count of this kind of entity by one when the session is saved.</summary>
    // Throws a PostgresException with the state UndefinedTable while the table is not known to exist.
    void Raise<T>(IDocumentSession session);
}
