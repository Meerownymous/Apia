using Marten;

namespace Apia.Postgres;

/// <summary>Counts that a session reads and raises, one for each kind of entity.</summary>
public interface ISessionCounts
{
    /// <summary>Creates the place of the counts if it is missing.</summary>
    Task Create();

    /// <summary>Count for this kind of entity.</summary>
    Task<long> Count<T>(IDocumentSession session);

    /// <summary>Raises the count for this kind of entity by one when the session is saved.</summary>
    void Raise<T>(IDocumentSession session);
}
