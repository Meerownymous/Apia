using Apia.Blobs;
using Apia.Composition;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Blobs;
using Apia.Tests.Entities;
using Apia.Tests.Identity;

namespace Apia.Tests.Backend;

/// <summary>The in-memory backend, its posts kept by a store of their own beside the stores Ram gives every other type.</summary>
public sealed class RamMemoriesWithPostStore : ITheoryMemories
{
    public IMemory Memory(IWarps warps) => Memory(warps, new RamContents());

    public IMemory Memory<T>(IWarps warps, IStore<T> store) =>
        Composed(
            warps,
            new RamContents(),
            PostStore()
                .With(_ => store)
        );

    public IMemory Memory(IWarps warps, IContents contents) => Composed(warps, contents, PostStore());

    private static IMemory Composed(IWarps warps, IContents contents, IStoresPerCommit<IStagedWritings> stores) =>
        new ExampleBlobMemory(
            contents,
            warps,
            new RamMemory(new ExampleIdentities(), warps, stores)
        );

    private static IStoresPerCommit<IStagedWritings> PostStore() =>
        new EmptyStores<IStagedWritings>()
            .With(writings =>
                new RamStore<Post>(
                    new GivenIdentity<Post>(new ExampleIdentities()),
                    writings
                )
            );
}
