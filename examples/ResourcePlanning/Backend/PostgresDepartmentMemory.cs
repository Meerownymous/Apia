using Apia.Memory;
using Apia.Postgres;

namespace ResourcePlanning.Backend;

/// <summary>A department kept in a Postgres schema.</summary>
public sealed class PostgresDepartmentMemory(string connection, string schema) : MemoryEnvelope(
    new PostgresMemory(
        connection,
        schema,
        new DepartmentBlueprint()
    )
);
