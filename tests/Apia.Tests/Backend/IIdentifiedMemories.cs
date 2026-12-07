using Apia.Identity;
using Apia.Memory;

namespace Apia.Tests.Backend;

/// <summary>Memories over one storage technique, composed the short way, one per theory row.</summary>
public interface IIdentifiedMemories
{
    /// <summary>A fresh memory over this backend with storage of its own, given the identities alone.</summary>
    IMemory Memory(IIdentities identities);
}
