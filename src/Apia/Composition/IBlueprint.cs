using Apia.Identity;
using Apia.Memory;

namespace Apia.Composition;

/// <summary>Entity types, each with its id and its features.</summary>
public interface IBlueprint
{
    /// <summary>The identities of everything that is stored of these types.</summary>
    IIdentities Identities();

    /// <summary>The given memory, offering the features of these types as well.</summary>
    IMemory Memory(IMemory inner);
}
