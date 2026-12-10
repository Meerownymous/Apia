using Apia.Identity;
using Apia.Memory;
using Apia.Query;

namespace Apia.Composition;

/// <summary>
/// The entity types of a memory, each with its id and the features it has; list one <see cref="Blueprint{T}"/> per
/// type where the memory is made.
/// </summary>
public interface IBlueprints
{
    /// <summary>The identities of everything the memory stores for these types.</summary>
    IIdentities Identities();

    /// <summary>The given memory, offering the features of these types as well, its queries answered through the given warps.</summary>
    IMemory Memory(IWarps warps, IMemory inner);
}
