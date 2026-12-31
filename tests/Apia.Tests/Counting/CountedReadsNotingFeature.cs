using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Blobs;
using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Memory.Store;
using Apia.Memory.Branch.Counts;

namespace Apia.Tests.Counting;

/// <summary>Feature that changes nothing, but notes the counted reads its stores get.</summary>
public sealed class CountedReadsNotingFeature(List<ICountedReads> notedReads) : IFeature
{
    public IIdentities Identities<T>() => new EmptyIdentities();

    public IIndexes Indexes<T>() => new EmptyIndexes();

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory, IContents contents) => memory;

    public IStore<T> Imprinted<T>(IStore<T> store, ICountedReads reads, ICommitCounts counts)
    {
        lock (notedReads)
            notedReads.Add(reads);
        return store;
    }
}
