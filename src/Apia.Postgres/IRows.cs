using Npgsql;

namespace Apia.Postgres;

/// <summary>Rows of one kind of entity, as a source for an SQL statement.</summary>
public interface IRows
{
    /// <summary>Rows as SQL that fits after <c>from</c>, with every column.</summary>
    /// <remarks>It may open a connection.</remarks>
    // The values this SQL needs are added to the parameters.
    Task<string> Source(NpgsqlParameterCollection parameters);
}
