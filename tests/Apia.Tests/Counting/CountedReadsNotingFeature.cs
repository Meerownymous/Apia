using Apia.Identity;
using Apia.Memory.Blobs;
using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Memory.Store;
using Apia.Memory.Branch.Counts;

namespace Apia.Tests.Counting;

/// <summary>A feature that changes nothing and notes the counted reads that its stores get.</summary>
public sealed class CountedReadsNotingFeature(List<ICountedReads> notedReads) : IFeature
{
    public IIdentities Identities<T>() => new EmptyIdentities();

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory, IContents contents) => memory;

    public IStore<T> Imprinted<T>(IStore<T> store, ICountedReads reads, ICommitCounts counts)
    {
        // Several commits may imprint their stores at the same time, but a list can take only one addition at a time.
        lock (notedReads)
            notedReads.Add(reads);
        return store;
    }
}
