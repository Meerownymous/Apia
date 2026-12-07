using Apia.Identity;
using Apia.Memory;
using Xunit;

namespace Apia.Tests.Backend;

/// <summary>Postgres where this run reaches no database; building in it skips the test with the reason.</summary>
public sealed class UnreachableStorage(string reason) : IStorage
{
    public IMemory Memory(IIdentities identities)
        => throw new SkipException($"Postgres was not exercised: {reason}");
}
