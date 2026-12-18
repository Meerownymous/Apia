using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Memory.Store;
using Apia.Memory.Branch.Counts;

namespace Apia.Tests.Counting;

/// <summary>A feature that leaves the entity as it is, noting the counted reads its stores get in the given list.</summary>
public sealed class CountedReadsNotingFeature(List<ICountedReads> notedReads) : IFeature
{
    public IIdentities Identities<T>() => new EmptyIdentities();

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory) => memory;

    public IStores Imprinted<T>(IStores stores, ICountedReads reads, ICommitCounts counts)
    {
        // Commits imprint their stores at the same time, and a list takes one addition at a time.
        lock (notedReads)
            notedReads.Add(reads);
        return stores;
    }
}
