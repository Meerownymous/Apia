using System.Linq.Expressions;
using Apia.Memory.Store;
using Marten;
using OneOf;
using SocialNetwork.Discussion.UseCases.Likes;

namespace SocialNetwork.Backend;

/// <summary>
/// The given store of likes, queuing in the given session the change each write brings to the like count of each post,
/// which the given table keeps and the given creation makes.
/// </summary>
public sealed class LikeCountingStore(
    IDocumentSession session, string table, Lazy<Task> tableCreation, IStore<Like> inner
)
    : IStore<Like>
{
    public Task<OneOf<Versioned<Like>, NotFound>> Entity(Guid id) => inner.Entity(id);

    public Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids) => inner.Versions(ids);

    public IAsyncEnumerable<Like> All() => inner.All();

    public IAsyncEnumerable<Like> Matching(params Expression<Func<Like, bool>>[] conditions) => inner.Matching(conditions);

    public async Task Write(IReadOnlyCollection<Like> saved, IReadOnlyCollection<Guid> removed, Reads reads)
    {
        var changes = LikeCountChanges(
            saved,
            await Replaced(saved, removed)
        );
        await inner.Write(saved, removed, reads);
        // Created on a connection of its own, the table stands ahead of the transaction that writes to it.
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
    private async Task<IReadOnlyCollection<Like>> Replaced(IReadOnlyCollection<Like> saved, IReadOnlyCollection<Guid> removed)
    {
        var touchedIds = saved.Select(like => like.LikeId)
            .Concat(removed)
            .ToHashSet();
        return touchedIds.Count == 0
            ? []
            : await inner.Matching(like => touchedIds.Contains(like.LikeId))
                .ToListAsync();
    }

    /// <summary>
    /// The change of each post's like count, the saved likes counted in and the replaced ones out, sorted as Postgres
    /// sorts their post ids.
    /// </summary>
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
