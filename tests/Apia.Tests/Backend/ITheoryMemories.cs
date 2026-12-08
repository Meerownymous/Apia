using Apia.Blobs;
using Apia.Memory;
using Apia.Memory.Store;
using Apia.Query;

namespace Apia.Tests.Backend;

/// <summary>Memories over one storage technique, each one a fresh one, one per theory row.</summary>
public interface ITheoryMemories
{
    /// <summary>A fresh memory over this backend with storage of its own, the given warps and the shared identities.</summary>
    IMemory Memory(IWarps warps);

    /// <summary>A fresh memory like the one <see cref="Memory(IWarps)"/> gives, whose entities of type T the given store keeps.</summary>
    IMemory Memory<T>(IWarps warps, IStore<T> store);

    /// <summary>A fresh memory like the one <see cref="Memory(IWarps)"/> gives, keeping the raw data of its blobs in the given contents.</summary>
    IMemory Memory(IWarps warps, IContents contents);
}
