using Apia.Identity;
using Apia.Memory;
using Apia.Query;

namespace Apia.Ram;

/// <summary>The process as a storage; every memory built in it starts empty and keeps its own entities.</summary>
public sealed class RamStorage(IWarps warps) : IStorage
{
    /// <summary>A storage whose memories answer every query by its own implementation.</summary>
    public RamStorage()
        : this(new EmptyWarps())
    {
    }

    public IMemory Memory(IIdentities identities) => new RamMemory(identities, warps);
}
