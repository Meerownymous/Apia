using Npgsql;

namespace Apia.Postgres;

/// <summary>Rows that answer as the given function does.</summary>
public abstract class RowsEnvelope(Func<NpgsqlParameterCollection, Task<string>> parametersAsSource) : IRows
{
    /// <summary>The rows that answer as those given.</summary>
    public RowsEnvelope(IRows inner) : this(inner.Source) { }

    public Task<string> Source(NpgsqlParameterCollection parameters) => parametersAsSource(parameters);
}
