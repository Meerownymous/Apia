using Apia.Memory;
using Apia.Query;
using Xunit;

namespace Apia.Tests.Backend;

/// <summary>Postgres where this run reaches no database; asking it for a memory skips the test with the reason.</summary>
public sealed class UnreachablePostgres(string reason) : ITheoryMemories
{
    public IMemory Memory(IWarps warps)
        => throw new SkipException($"Postgres was not exercised: {reason}");
}
