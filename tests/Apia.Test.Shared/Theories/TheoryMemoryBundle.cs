using Apia.Query;
using Apia.Test.Shared.Databases;
using Xunit;

namespace Apia.Test.Shared.Theories;

/// <summary>Theory memories of every backend.</summary>
// Postgres is only used if APIA_POSTGRES_CONNECTION names a database.
public sealed class TheoryMemoryBundle : TheoryData<ITheoryMemory>
{
    /// <summary>Theory memories without warps.</summary>
    public TheoryMemoryBundle() : this(new EmptyWarps()) { }

    public TheoryMemoryBundle(IWarps warps)
    {
        Add(new RamTheoryMemory(warps));
        Add(new FileTheoryMemory(warps));
        Add(
            new PostgresTheoryMemory(
                new PostgresServer(),
                warps
            )
        );
    }
}
