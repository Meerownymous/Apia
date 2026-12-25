using Apia.Identity;
using Apia.Memory.Blobs;
using Apia.Memory.Blueprint;
using Apia.Memory.Branch.Counts;

namespace Apia.Memory.Store;

/// <summary>The feature of a seldom written entity, whose store remembers all its entities until one changes.</summary>
public sealed class SeldomWrittenFeature : IFeature
{
    public IIdentities Identities<T>() => new EmptyIdentities();

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory, IContents contents) => memory;

    public IStore<T> Imprinted<T>(IStore<T> store, ICountedReads reads, ICommitCounts counts) =>
        new RememberingStore<T>(store, reads, counts);
}
