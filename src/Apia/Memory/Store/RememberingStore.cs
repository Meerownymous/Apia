using Apia.Memory.Branch.Counts;
using OneOf;

namespace Apia.Memory.Store;

/// <summary>Store that remembers all its entities until a commit changes one.</summary>
public sealed class RememberingStore<T> : StoreEnvelope<T>
{
    /// <summary>Below every real commit count.</summary>
    private const long NO_COUNT = -1;

    public RememberingStore(IStore<T> inner, ICountedReads reads, ICommitCounts counts)
        : this(
            inner,
            reads,
            counts,
            new VolatileValue<RememberedEntities>(
                UnreadEntities(NO_COUNT)
            )
        )
    {
    }

    private RememberingStore(
        IStore<T> inner, ICountedReads reads, ICommitCounts counts, IReplaceableValue<RememberedEntities> rememberedEntities
    )
        : base(
            inner.Entity,
            inner.Versions,
            () =>
                reads.Entities<T>((count, store) =>
                    RememberedOrStored(
                        RememberedForCount(rememberedEntities, count),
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

    private static IAsyncEnumerable<T> RememberedOrStored(
        RememberedEntities remembered, IStore<T> store, IReplaceableValue<RememberedEntities> rememberedEntities
    ) =>
        remembered.All.Match(
            entities => entities.ToAsyncEnumerable(),
            _ => RememberedOnceRead(store.All(), rememberedEntities, remembered)
        );

    private static async IAsyncEnumerable<T> RememberedOnceRead(
        IAsyncEnumerable<T> entities, IReplaceableValue<RememberedEntities> rememberedEntities, RememberedEntities remembered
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
            if (ReferenceEquals(rememberedEntities.Value(), remembered))
                rememberedEntities.Replace(remembered with { All = readEntities });
        }
    }

    private static RememberedEntities RememberedForCount(IReplaceableValue<RememberedEntities> rememberedEntities, long count)
    {
        // A lower count comes from older data and leaves what is remembered in place.
        RememberedEntities remembered;
        lock (rememberedEntities)
        {
            if (count > rememberedEntities.Value().Count)
                rememberedEntities.Replace(
                    UnreadEntities(count)
                );
            remembered = count == rememberedEntities.Value().Count ? rememberedEntities.Value() : UnreadEntities(count);
        }
        return remembered;
    }

    private static RememberedEntities UnreadEntities(long count) => new(count, new None());

    /// <summary>All entities at one commit count, if they have been read.</summary>
    private sealed record RememberedEntities(long Count, OneOf<IReadOnlyCollection<T>, None> All);
}
