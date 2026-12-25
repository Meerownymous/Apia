using Npgsql;

namespace Apia.Postgres;

/// <summary>Rows made of the given function.</summary>
public abstract class RowsEnvelope(Func<NpgsqlParameterCollection, Task<string>> parametersAsSource) : IRows
{
    /// <summary>The rows that behave as the given ones.</summary>
    public RowsEnvelope(IRows inner) : this(inner.Source) { }

    public Task<string> Source(NpgsqlParameterCollection parameters) => parametersAsSource(parameters);
}
