using Apia.Memory;
using Apia.Postgres;
using Apia.Query;
using Apia.Test.Shared.Databases;

namespace Apia.Test.Shared.Theories;

/// <summary>A theory memory in a fresh schema, whose memories hold what an earlier one committed there.</summary>
public sealed class PostgresTheoryMemory : TheoryMemoryEnvelope
{
    /// <summary>A theory memory on the server, whose memories answer every query by its own implementation.</summary>
    public PostgresTheoryMemory(IServer server)
        : this(
            server,
            new Lazy<string>(Fresh)
        )
    {
    }

    /// <summary>A theory memory on the server, whose memories answer through the given warps.</summary>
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

    /// <summary>The connection with a small pool, whose idle connections close after a second.</summary>
    private static string Pooled(string connection) =>
        $"{connection};Maximum Pool Size=4;Connection Idle Lifetime=1;Connection Pruning Interval=1";

    /// <summary>A schema of its own.</summary>
    private static string Fresh() => $"apia_{Guid.NewGuid():N}";
}
