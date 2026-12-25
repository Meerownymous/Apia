using Npgsql;

namespace Apia.Postgres;

/// <summary>The rows of one kind of entity, which an SQL statement can select from.</summary>
public interface IRows
{
    /// <summary>The rows as SQL that fits after <c>from</c>, with every column of the table.</summary>
    /// <remarks>It may open a connection.</remarks>
    // The values that this SQL needs are added to the parameters.
    Task<string> Source(NpgsqlParameterCollection parameters);
}
