using Apia.Memory;
using Apia.Postgres;
using Apia.Query;

namespace ResourcePlanning.Backend;

/// <summary>A department kept in a Postgres schema, which answers queries through the given warps.</summary>
public sealed class PostgresDepartmentMemory(string connection, string schema, IWarps warps) : MemoryEnvelope(
    new PostgresMemory(
        connection,
        schema,
        warps,
        new DepartmentBlueprint()
    )
)
{
    /// <summary>A department kept in the schema of the database at the connection string, whose queries answer by themselves.</summary>
    public PostgresDepartmentMemory(string connection, string schema) : this(connection, schema, new EmptyWarps()) { }
}
