using Npgsql;

namespace Apia.Postgres;

/// <summary>Rows of one entity, for a statement in SQL to read from.</summary>
public interface IRows
{
    /// <summary>
    /// The rows as they stand behind <c>from</c>, each column of the table included; their values join the parameters.
    /// </summary>
    /// <remarks>It may take a connection from the pool.</remarks>
    Task<string> Source(NpgsqlParameterCollection parameters);
}
