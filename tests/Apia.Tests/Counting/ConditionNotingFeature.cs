using System.Linq.Expressions;
using Apia.Identity;
using Apia.Indexes;
using Apia.Memory;
using Apia.Memory.Blobs;
using Apia.Memory.Blueprint;
using Apia.Memory.Branch.Counts;
using Apia.Memory.Store;

namespace Apia.Tests.Counting;

/// <summary>Feature whose store notes the conditions of each read that has any.</summary>
public sealed class ConditionNotingFeature(List<string> askedConditions) : IFeature
{
    public IIdentities Identities<T>() => new EmptyIdentities();

    public IIndexes Indexes<T>() => new EmptyIndexes();

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory, IContents contents) => memory;

    public IStore<T> Imprinted<T>(IStore<T> store, ICountedReads reads, ICommitCounts counts) =>
        new ConditionNotingStore<T>(store, askedConditions);

    /// <summary>Store that notes the conditions of each of these reads as one text.</summary>
    private sealed class ConditionNotingStore<T>(IStore<T> inner, List<string> askedConditions)
        : StoreEnvelope<T>(
            inner.Entity,
            inner.Versions,
            inner.All,
            conditions =>
            {
                lock (askedConditions)
                    askedConditions.Add(
                        Text(conditions)
                    );
                return inner.Matching(conditions);
            },
            inner.Write
        )
    {
        private static string Text(IEnumerable<Expression<Func<T, bool>>> conditions) =>
            string.Join(", ", conditions);
    }
}
