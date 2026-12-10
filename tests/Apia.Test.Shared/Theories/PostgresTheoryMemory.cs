using Apia.Composition;
using Apia.Postgres;
using Apia.Query;

namespace Apia.Test.Shared.Theories;

/// <summary>A theory memory in a fresh schema, whose memories hold what an earlier one committed there.</summary>
public sealed class PostgresTheoryMemory : TheoryMemoryEnvelope
{
    /// <summary>A theory memory over the connection, whose memories answer every query by its own implementation.</summary>
    public PostgresTheoryMemory(string connection)
        : this(
            connection,
            new Lazy<string>(Fresh)
        )
    {
    }

    /// <summary>A theory memory over the connection, whose memories answer through the given warps.</summary>
    public PostgresTheoryMemory(string connection, IWarps warps)
        : this(
            connection,
            new Lazy<string>(Fresh),
            warps
        )
    {
    }

    private PostgresTheoryMemory(string connection, Lazy<string> schema)
        : base(identities =>
            new PostgresMemory(
                Pooled(connection),
                schema.Value,
                identities
            )
        )
    {
    }

    private PostgresTheoryMemory(string connection, Lazy<string> schema, IWarps warps)
        : base(identities =>
            new PostgresMemory(
                Pooled(connection),
                schema.Value,
                new JoinedIdentities(identities),
                warps
            )
        )
    {
    }

    /// <summary>The connection with a small pool, whose idle connections close soon after a theory ends.</summary>
    private static string Pooled(string connection) =>
        $"{connection};Maximum Pool Size=4;Connection Idle Lifetime=1;Connection Pruning Interval=1";

    /// <summary>A schema of its own.</summary>
    private static string Fresh() => $"apia_{Guid.NewGuid():N}";
}
