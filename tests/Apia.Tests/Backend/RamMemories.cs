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
    public IMemory Memory(IWarps warps) => new RamMemory(new ExampleIdentities(), warps, new ExampleBlobs());

    public IMemory Memory<T>(IWarps warps, IStore<T> store) =>
        new RamMemory(
            new ExampleIdentities(),
            warps,
            new ExampleBlobs(),
            new EmptyStores<ICollection<IWriting>>()
                .With(_ => store)
        );

    public IMemory Memory(IWarps warps, IContents contents) =>
        new RamMemory(
            new ExampleIdentities(),
            warps,
            new ExampleBlobs(),
            contents,
            new EmptyStores<ICollection<IWriting>>()
        );
}
