using Apia.Memory.Blobs;
using Apia.Memory.Store;
using Apia.Memory;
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
            new EmptyChangeSetStores<IWritingChangeSet>()
                .With(_ => store)
        );

    public IMemory Memory(IWarps warps, IContents contents) =>
        Composed(
            warps,
            contents,
            new EmptyChangeSetStores<IWritingChangeSet>()
        );

    private static IMemory Composed(IWarps warps, IContents contents, IChangeSetStores<IWritingChangeSet> changeSetStores) =>
        new RamMemory(
            warps,
            changeSetStores,
            new ExampleBlueprint(contents)
        );
}
