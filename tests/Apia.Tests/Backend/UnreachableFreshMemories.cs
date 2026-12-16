using Apia.Memory.Blueprint;
using Apia.Memory.Blobs;
using Apia.Memory;
using Apia.Memory.Store;
using Apia.Query;
using Xunit;

namespace Apia.Tests.Backend;

/// <summary>Fresh memories out of reach: asked for one, they throw a SkipException naming the reason.</summary>
public sealed class UnreachableFreshMemories(string reason) : IFreshMemories
{
    public IMemory Memory(IWarps warps) => throw Skipped();

    public IMemory Memory<T>(IWarps warps, IStore<T> store) => throw Skipped();

    public IMemory Memory(IWarps warps, IContents contents) => throw Skipped();

    public IMemory Memory(IWarps warps, IFeature[] postFeatures) => throw Skipped();

    private SkipException Skipped() => new($"Postgres was not exercised: {reason}");
}
