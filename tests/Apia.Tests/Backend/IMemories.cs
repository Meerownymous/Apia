using Apia.Memory.Blueprint;
using Apia.Memory.Blobs;
using Apia.Memory;
using Apia.Memory.Store;
using Apia.Query;

namespace Apia.Tests.Backend;

/// <summary>Several memories.</summary>
public interface IMemories
{
    /// <summary>Memory that answers queries with the given warps.</summary>
    IMemory Memory(IWarps warps);

    /// <summary>Memory with these warps that keeps one entity in the given store.</summary>
    IMemory Memory<T>(IWarps warps, IStore<T> store);

    /// <summary>Memory with these warps that keeps raw data in the given contents.</summary>
    IMemory Memory(IWarps warps, IContents contents);

    /// <summary>Memory with these warps, whose posts have the given features.</summary>
    IMemory Memory(IWarps warps, IFeature[] postFeatures);
}
