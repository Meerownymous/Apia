using Apia.Memory.Blueprint;
using Apia.Memory.Blobs;
using Apia.Memory;
using Apia.Memory.Store;
using Apia.Query;

namespace Apia.Tests.Backend;

/// <summary>Empty memories of the example entities, each with its own storage.</summary>
public interface IFreshMemories
{
    /// <summary>A new memory that answers queries through the given warps.</summary>
    IMemory Memory(IWarps warps);

    /// <summary>A new memory that answers queries through the warps and keeps one entity in the given store.</summary>
    IMemory Memory<T>(IWarps warps, IStore<T> store);

    /// <summary>A new memory that answers queries through the warps and keeps raw data in the given contents.</summary>
    IMemory Memory(IWarps warps, IContents contents);

    /// <summary>A new memory that answers queries through the warps, and whose posts have the given features.</summary>
    IMemory Memory(IWarps warps, IFeature[] postFeatures);
}
