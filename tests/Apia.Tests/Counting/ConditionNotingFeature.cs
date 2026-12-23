using Apia.Memory.Blobs;
using System.Linq.Expressions;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Memory.Branch.Counts;
using Apia.Memory.Store;

namespace Apia.Tests.Counting;

/// <summary>A feature whose store notes the conditions of every narrowed read of the entity, one entry per read.</summary>
public sealed class ConditionNotingFeature(List<string> askedConditions) : IFeature
{
    public IIdentities Identities<T>() => new EmptyIdentities();

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory, IContents contents) => memory;

    public IStore<T> Imprinted<T>(IStore<T> store, ICountedReads reads, ICommitCounts counts) =>
        new ConditionNotingStore<T>(store, askedConditions);

    /// <summary>The given store, noting the conditions of every narrowed read as one text.</summary>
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
        /// <summary>The conditions as one text, joined by commas.</summary>
        private static string Text(IEnumerable<Expression<Func<T, bool>>> conditions) =>
            string.Join(", ", conditions);
    }
}
