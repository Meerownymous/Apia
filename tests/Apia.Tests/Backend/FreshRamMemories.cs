using Apia.Memory.Blobs;
using Apia.Composition;
using Apia.Memory;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Identity;

namespace Apia.Tests.Backend;

/// <summary>Memories in the process.</summary>
public sealed class FreshRamMemories : IFreshMemories
{
    public IMemory Memory(IWarps warps) => Memory(warps, new RamContents());

    public IMemory Memory<T>(IWarps warps, IStore<T> store) =>
        Composed(
            warps,
            new RamContents(),
            new EmptyTargetedStores<IStagedWritings>()
                .With(_ => store)
        );

    public IMemory Memory(IWarps warps, IContents contents) =>
        Composed(
            warps,
            contents,
            new EmptyTargetedStores<IStagedWritings>()
        );

    private static IMemory Composed(IWarps warps, IContents contents, ITargetedStores<IStagedWritings> stores) =>
        new RamMemory(
            warps,
            stores,
            new ExampleBlueprints(contents)
        );
}
