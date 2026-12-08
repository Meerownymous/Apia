using Apia.Composition;
using Apia.Memory;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Identity;

namespace Apia.Tests.Backend;

/// <summary>The in-memory backend.</summary>
public sealed class RamMemories : ITheoryMemories
{
    public IMemory Memory(IWarps warps) => new RamMemory(new ExampleIdentities(), warps);

    public IMemory Memory<T>(IWarps warps, IStore<T> store) =>
        new RamMemory(
            new ExampleIdentities(),
            warps,
            new EmptyStores<ICollection<IWriting>>()
                .With(_ => store)
        );
}
