using Apia.Identity;
using Apia.Memory;
using Apia.Ram;

namespace Apia.Tests.Backend;

/// <summary>The in-memory backend, composed from identities alone.</summary>
public sealed class IdentifiedRamMemories : IIdentifiedMemories
{
    public IMemory Memory(params IIdentities[] identities) => new RamMemory(identities);
}
