using Apia.Identity;
using Apia.Memory;

namespace Apia.Composition;

/// <summary>An ability an entity type has beyond being stored.</summary>
public interface IFeature
{
    /// <summary>The given identities, and those of what this feature stores for type T.</summary>
    IIdentities Identities<T>(IIdentities inner);

    /// <summary>The given memory, offering this feature for type T, whose id the given identities state.</summary>
    IMemory Memory<T>(IIdentities identities, IMemory inner);
}
