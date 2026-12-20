using System.Runtime.CompilerServices;
using Apia.Memory.Branch.Counts;
using OneOf;

namespace Apia.Memory.Store;

/// <summary>A store that answers a read of all entities again while their commit count stands, and raises the count as it writes.</summary>
public sealed class RememberingStore<T> : StoreEnvelope<T>
{
    /// <summary>A count below every count of commits.</summary>
    private const long NO_COUNT = -1;

    /// <summary>The given store, remembering all entities under the commit count the reads give beside them.</summary>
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
                reads.Entities<T>((count, stores) =>
                    All(
                        Renewed(rememberedEntities, count),
                        stores.Store<T>(),
                        rememberedEntities
                    )
                ),
            inner.Matching,
            async (saved, removed, writeReads) =>
            {
                await inner.Write(saved, removed, writeReads);
                // Raised in the write of the commit, so the count moves with the entities, and only where they change.
                if (saved.Count + removed.Count > 0)
                    await counts.Raise<T>();
            }
        )
    {
    }

    /// <summary>All entities, as remembered or read from the store and remembered.</summary>
    private static IAsyncEnumerable<T> All(
        RememberedEntities remembered, IStore<T> store, StrongBox<RememberedEntities> rememberedEntities
    ) =>
        remembered.All.Match(
            entities => entities.ToAsyncEnumerable(),
            _ => Remembered(store.All(), rememberedEntities, remembered)
        );

    /// <summary>The entities, remembered as all of them once read to their end.</summary>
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
            // A count that moved meanwhile has renewed what is remembered, and the entities belong to the old count.
            if (ReferenceEquals(rememberedEntities.Value, remembered))
                rememberedEntities.Value = remembered with { All = readEntities };
        }
    }

    /// <summary>
    /// The entities remembered under the count, forgotten where the count moved past them, and unread ones for a count behind.
    /// </summary>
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

    /// <summary>The entities under the count, none of them read yet.</summary>
    private static RememberedEntities UnreadEntities(long count) => new(count, new None());

    /// <summary>All entities of the store under one commit count, where they were read.</summary>
    private sealed record RememberedEntities(long Count, OneOf<IReadOnlyCollection<T>, None> All);
}
