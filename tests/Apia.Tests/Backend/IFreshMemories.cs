using Apia.Memory.Blobs;
using Apia.Memory;
using Apia.Memory.Store;
using Apia.Query;

namespace Apia.Tests.Backend;

/// <summary>Memories of the example entity types, each with storage of its own.</summary>
public interface IFreshMemories
{
    /// <summary>A fresh memory answering queries through the given warps.</summary>
    IMemory Memory(IWarps warps);

    /// <summary>A fresh memory answering queries through the given warps, whose entities of type T the given store keeps.</summary>
    IMemory Memory<T>(IWarps warps, IStore<T> store);

    /// <summary>A fresh memory answering queries through the given warps, the raw data of its blobs in the given contents.</summary>
    IMemory Memory(IWarps warps, IContents contents);
}
