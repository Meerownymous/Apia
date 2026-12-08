using Apia.File;
using Apia.Identity;
using Apia.Memory;

namespace Apia.Tests.Backend;

/// <summary>The file backend composed from identities alone, each memory under a directory of its own.</summary>
public sealed class IdentifiedFileMemories : IIdentifiedMemories
{
    public IMemory Memory(params IIdentities[] identities) =>
        new FileMemory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}"),
            identities
        );
}
