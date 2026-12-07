using Apia.Identity;
using Apia.Memory;
using Xunit;

namespace Apia.Tests.Backend;

/// <summary>Postgres where this run reaches no database; asking it for a memory skips the test with the reason.</summary>
public sealed class UnreachableIdentifiedPostgres(string reason) : IIdentifiedMemories
{
    public IMemory Memory(params IIdentities[] identities)
        => throw new SkipException($"Postgres was not exercised: {reason}");
}
