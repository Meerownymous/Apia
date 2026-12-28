using Apia.Memory;
using Apia.Postgres;
using Apia.Query;
using Apia.Test.Shared.Databases;

namespace Apia.Test.Shared.Theories;

/// <summary>Theory memory in a new schema, whose memories have what an earlier one committed there.</summary>
public sealed class PostgresTheoryMemory : TheoryMemoryEnvelope
{
    /// <summary>Theory memory without warps.</summary>
    public PostgresTheoryMemory(IServer server)
        : this(
            server,
            new Lazy<string>(NewSchemaName)
        )
    {
    }

    public PostgresTheoryMemory(IServer server, IWarps warps)
        : this(
            server,
            new Lazy<string>(NewSchemaName),
            warps
        )
    {
    }

    private PostgresTheoryMemory(IServer server, Lazy<string> schema)
        : base(blueprints =>
            new DeterminismVerifyingMemory(
                new PostgresMemory(
                    WithShortLivedPool(server.ConnectionString()),
                    schema.Value,
                    blueprints
                )
            )
        )
    {
    }

    private PostgresTheoryMemory(IServer server, Lazy<string> schema, IWarps warps)
        : base(blueprints =>
            new DeterminismVerifyingMemory(
                new PostgresMemory(
                    WithShortLivedPool(server.ConnectionString()),
                    schema.Value,
                    warps,
                    blueprints
                )
            )
        )
    {
    }

    private static string WithShortLivedPool(string connection) =>
        $"{connection};Maximum Pool Size=4;Connection Idle Lifetime=1;Connection Pruning Interval=1";

    private static string NewSchemaName() => $"apia_{Guid.NewGuid():N}";
}
