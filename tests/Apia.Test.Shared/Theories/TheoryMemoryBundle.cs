using Apia.Query;
using Apia.Test.Shared.Databases;
using Xunit;

namespace Apia.Test.Shared.Theories;

/// <summary>A theory memory on every backend, Postgres where APIA_POSTGRES_CONNECTION names a database.</summary>
public sealed class TheoryMemoryBundle : TheoryData<ITheoryMemory>
{
    /// <summary>The theory memories whose memories answer every query by its own implementation.</summary>
    public TheoryMemoryBundle() : this(new EmptyWarps()) { }

    /// <summary>The theory memories whose memories answer through the given warps.</summary>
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
