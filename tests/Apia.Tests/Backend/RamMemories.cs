using Apia.Tests.Blobs;
using Apia.Memory;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Identity;

namespace Apia.Tests.Backend;

/// <summary>The in-memory backend.</summary>
public sealed class RamMemories : ITheoryMemories
{
    public IMemory Memory(IWarps warps) => new RamMemory(new ExampleIdentities(), warps, new ExampleBlobs());
}
