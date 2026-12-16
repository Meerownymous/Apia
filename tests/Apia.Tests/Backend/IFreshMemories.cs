using Apia.Memory.Blueprint;
using Apia.Memory.Blobs;
using Apia.Memory;
using Apia.Memory.Store;
using Apia.Query;

namespace Apia.Tests.Backend;

/// <summary>Memories of the example entities, each with storage of its own.</summary>
public interface IFreshMemories
{
    /// <summary>A fresh memory that answers queries through the given warps.</summary>
    IMemory Memory(IWarps warps);

    /// <summary>A fresh memory that answers through the warps and keeps one entity in the given store.</summary>
    IMemory Memory<T>(IWarps warps, IStore<T> store);

    /// <summary>
    /// A fresh memory that answers through the warps and keeps the raw data of its blobs in the given contents.
    /// </summary>
    IMemory Memory(IWarps warps, IContents contents);

    /// <summary>A fresh memory that answers through the warps, its posts with the given features.</summary>
    IMemory Memory(IWarps warps, IFeature[] postFeatures);
}
