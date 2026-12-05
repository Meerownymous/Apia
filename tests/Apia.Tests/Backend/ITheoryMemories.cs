using Apia.Memory;
using Apia.Query;

namespace Apia.Tests.Backend;

/// <summary>Memories over one storage technique, each one a fresh one, one per theory row.</summary>
public interface ITheoryMemories
{
    /// <summary>A fresh memory over this backend with storage of its own, the given overrides and the shared identities.</summary>
    IMemory Memory(IOverrides overrides);
}
