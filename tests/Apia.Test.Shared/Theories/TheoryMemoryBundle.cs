using Apia.Query;
using Apia.Test.Shared.Databases;
using Xunit;

namespace Apia.Test.Shared.Theories;

/// <summary>The theory memories of every backend.</summary>
// Postgres takes part only if APIA_POSTGRES_CONNECTION names a database.
public sealed class TheoryMemoryBundle : TheoryData<ITheoryMemory>
{
    /// <summary>The theory memories without warps.</summary>
    public TheoryMemoryBundle() : this(new EmptyWarps()) { }

    /// <summary>The theory memories that answer queries through the given warps.</summary>
    public TheoryMemoryBundle(IWarps warps)
    {
        Add(
            new RamTheoryMemory(warps)
        );
        Add(
            new FileTheoryMemory(warps)
        );
        Add(
            new PostgresTheoryMemory(
                new PostgresServer(),
                warps
            )
        );
    }
}
