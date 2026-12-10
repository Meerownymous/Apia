using Apia.Identity;
using Apia.Memory;
using Apia.Query;

namespace Apia.Composition;

/// <summary>What a memory offers for an entity type beyond storing it; a <see cref="Blueprint{T}"/> names the features its type has.</summary>
public interface IFeature
{
    /// <summary>The given identities, and those of what this feature stores for type T.</summary>
    IIdentities Identities<T>(IIdentities inner);

    /// <summary>The given memory, offering this feature for type T, whose ids the given identities state.</summary>
    IMemory Memory<T>(IIdentities identities, IWarps warps, IMemory inner);
}
