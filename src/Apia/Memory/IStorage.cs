using Apia.Identity;

namespace Apia.Memory;

/// <summary>A place memories are built in: one backend at one location, with the warps its queries take.</summary>
public interface IStorage
{
    /// <summary>
    /// A memory of the identified types in this storage. Each call builds another memory, with a pool or a lock of
    /// its own, so build it once per process.
    /// </summary>
    IMemory Memory(IIdentities identities);
}
