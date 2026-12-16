using Apia.Memory.Store;
using Marten;
using SocialNetwork.Discussion.UseCases.Likes;

namespace SocialNetwork.Backend;

/// <summary>
/// A store of likes that keeps the like count of each post in the same transaction as the likes.
/// </summary>
public sealed class LikeCountingStore(
    IDocumentSession session, string table, Lazy<Task> tableCreation, IStore<Like> inner
)
    : StoreEnvelope<Like>(
        inner.Entity,
        inner.Versions,
        inner.All,
        inner.Matching,
        (saved, removed, reads) => LikeCountingWrite(session, table, tableCreation, inner, saved, removed, reads)
    )
{
    /// <summary>The write of the likes, with the change of each post's like count.</summary>
    private static async Task LikeCountingWrite(
        IDocumentSession session,
        string table,
        Lazy<Task> tableCreation,
        IStore<Like> inner,
        IReadOnlyCollection<Like> saved,
        IReadOnlyCollection<Guid> removed,
        Reads reads
    )
    {
        var changes = LikeCountChanges(
            saved,
            await Replaced(inner, saved, removed)
        );
        await inner.Write(saved, removed, reads);
        // Created on a connection of its own, the table exists before the transaction that writes to it.
        await tableCreation.Value;
        if (changes.Count > 0)
            session.QueueSqlCommand(
                $"insert into {table} as counted (post_id, likes) select * from unnest(?, ?) "
                + "on conflict (post_id) do update set likes = counted.likes + excluded.likes",
                changes.Keys.ToArray(),
                changes.Values.ToArray()
            );
    }

    /// <summary>The stored likes that the saved ones replace and the removed ones name.</summary>
    private static async Task<IReadOnlyCollection<Like>> Replaced(
        IStore<Like> inner,
        IReadOnlyCollection<Like> saved,
        IReadOnlyCollection<Guid> removed
    )
    {
        var touchedIds = saved.Select(like => like.LikeId)
            .Concat(removed)
            .ToHashSet();
        return touchedIds.Count == 0
            ? []
            : await inner.Matching(like => touchedIds.Contains(like.LikeId))
                .ToListAsync();
    }

    /// <summary>The change of each post's like count, in the order Postgres sorts the post ids.</summary>
    private static SortedDictionary<Guid, int> LikeCountChanges(IEnumerable<Like> saved, IEnumerable<Like> replaced) =>
        new(
            saved.Select(like => (like.PostId, Change: 1))
                .Concat(
                    replaced.Select(like => (like.PostId, Change: -1))
                ).GroupBy(change => change.PostId)
                .Where(changes => changes.Sum(change => change.Change) != 0)
                .ToDictionary(
                    changes => changes.Key,
                    changes => changes.Sum(change => change.Change)
                ),
            // Two commits lock the rows of the like counts in this order alike, so the later one waits.
            Comparer<Guid>.Create(
                (left, right) =>
                    string.CompareOrdinal(
                        left.ToString("N"),
                        right.ToString("N")
                    )
            )
        );
}
