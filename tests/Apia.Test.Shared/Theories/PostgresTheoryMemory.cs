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
            new Lazy<string>(Fresh)
        )
    {
    }

    public PostgresTheoryMemory(IServer server, IWarps warps)
        : this(
            server,
            new Lazy<string>(Fresh),
            warps
        )
    {
    }

    private PostgresTheoryMemory(IServer server, Lazy<string> schema)
        : base(blueprints =>
            new DeterminismVerifyingMemory(
                new PostgresMemory(
                    Pooled(server.ConnectionString()),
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
                    Pooled(server.ConnectionString()),
                    schema.Value,
                    warps,
                    blueprints
                )
            )
        )
    {
    }

    /// <summary>Connection string with a small pool that closes idle connections after one second.</summary>
    private static string Pooled(string connection) =>
        $"{connection};Maximum Pool Size=4;Connection Idle Lifetime=1;Connection Pruning Interval=1";

    /// <summary>Name of a new schema.</summary>
    private static string Fresh() => $"apia_{Guid.NewGuid():N}";
}
