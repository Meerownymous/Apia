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
    public IMemory Memory(IWarps warps) => new RamMemory(new ExampleIdentities(), warps, new ExampleBlobs(), PostStore());

    public IMemory Memory<T>(IWarps warps, IStore<T> store) =>
        new RamMemory(
            new ExampleIdentities(),
            warps,
            new ExampleBlobs(),
            PostStore()
                .With(_ => store)
        );

    public IMemory Memory(IWarps warps, IContents contents) =>
        new RamMemory(
            new ExampleIdentities(),
            warps,
            new ExampleBlobs(),
            contents,
            PostStore()
        );

    private static IStoresPerCommit<ICollection<IWriting>> PostStore() =>
        new EmptyStores<ICollection<IWriting>>()
            .With(held =>
                new RamStore<Post>(
                    new GivenIdentity<Post>(new ExampleIdentities()),
                    held
                )
            );
}
