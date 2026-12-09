using Apia.Blobs;
using Apia.Composition;
using Apia.Memory;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Blobs;
using Apia.Tests.Identity;

namespace Apia.Tests.Backend;

/// <summary>The in-memory backend.</summary>
public sealed class RamMemories : ITheoryMemories
{
    public IMemory Memory(IWarps warps) => Memory(warps, new RamContents());

    public IMemory Memory<T>(IWarps warps, IStore<T> store) =>
        Composed(
            warps,
            new RamContents(),
            new EmptyStores<IStagedWritings>()
                .With(_ => store)
        );

    public IMemory Memory(IWarps warps, IContents contents) =>
        Composed(
            warps,
            contents,
            new EmptyStores<IStagedWritings>()
        );

    private static IMemory Composed(IWarps warps, IContents contents, IStoresPerCommit<IStagedWritings> stores) =>
        new ExampleBlobMemory(
            contents,
            warps,
            new RamMemory(new ExampleIdentities(), warps, stores)
        );
}
