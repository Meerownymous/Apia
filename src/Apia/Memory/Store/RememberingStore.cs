using System.Runtime.CompilerServices;
using Apia.Memory.Branch.Counts;
using OneOf;

namespace Apia.Memory.Store;

/// <summary>A store that remembers all its entities until a commit changes one of them.</summary>
// The commit count tells whether one has changed, and each write raises it.
public sealed class RememberingStore<T> : StoreEnvelope<T>
{
    /// <summary>A count below every real commit count.</summary>
    private const long NO_COUNT = -1;

    /// <summary>The given store, with nothing remembered yet.</summary>
    public RememberingStore(IStore<T> inner, ICountedReads reads, ICommitCounts counts)
        : this(
            inner,
            reads,
            counts,
            new StrongBox<RememberedEntities>(
                UnreadEntities(NO_COUNT)
            )
        )
    {
    }

    private RememberingStore(
        IStore<T> inner, ICountedReads reads, ICommitCounts counts, StrongBox<RememberedEntities> rememberedEntities
    )
        : base(
            inner.Entity,
            inner.Versions,
            () =>
                reads.Entities<T>((count, store) =>
                    All(
                        Renewed(rememberedEntities, count),
                        store,
                        rememberedEntities
                    )
                ),
            inner.Matching,
            async (saved, removed, writeReads) =>
            {
                await inner.Write(saved, removed, writeReads);
                // The count is raised in the same commit, so it moves together with the entities, and only if something
                // was written.
                if (saved.Count + removed.Count > 0)
                    await counts.Raise<T>();
            }
        )
    {
    }

    /// <summary>All entities, from what is remembered or else from the store.</summary>
    private static IAsyncEnumerable<T> All(
        RememberedEntities remembered, IStore<T> store, StrongBox<RememberedEntities> rememberedEntities
    ) =>
        remembered.All.Match(
            entities => entities.ToAsyncEnumerable(),
            _ => Remembered(store.All(), rememberedEntities, remembered)
        );

    /// <summary>The entities, which are remembered once they have been read to the end.</summary>
    private static async IAsyncEnumerable<T> Remembered(
        IAsyncEnumerable<T> entities, StrongBox<RememberedEntities> rememberedEntities, RememberedEntities remembered
    )
    {
        var readEntities = new List<T>();
        await foreach (var entity in entities)
        {
            readEntities.Add(entity);
            yield return entity;
        }
        lock (rememberedEntities)
        {
            // If the count has moved meanwhile, these entities belong to the old count and are not remembered.
            if (ReferenceEquals(rememberedEntities.Value, remembered))
                rememberedEntities.Value = remembered with { All = readEntities };
        }
    }

    /// <summary>What is remembered for this count, which is nothing if the count has moved.</summary>
    // A lower count comes from an older state of the data and leaves what is remembered in place.
    private static RememberedEntities Renewed(StrongBox<RememberedEntities> rememberedEntities, long count)
    {
        RememberedEntities remembered;
        lock (rememberedEntities)
        {
            // StrongBox declares its value as maybe missing, and this one always has one.
#pragma warning disable STRICT1024
            if (count > rememberedEntities.Value!.Count)
#pragma warning restore STRICT1024
                rememberedEntities.Value = UnreadEntities(count);
            remembered = count == rememberedEntities.Value.Count ? rememberedEntities.Value : UnreadEntities(count);
        }
        return remembered;
    }

    /// <summary>The entities for this count, with nothing read yet.</summary>
    private static RememberedEntities UnreadEntities(long count) => new(count, new None());

    /// <summary>All entities of the store at one commit count, if they have been read.</summary>
    private sealed record RememberedEntities(long Count, OneOf<IReadOnlyCollection<T>, None> All);
}
