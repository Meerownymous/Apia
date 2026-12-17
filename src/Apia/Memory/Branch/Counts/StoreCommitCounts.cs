using System.Security.Cryptography;
using System.Text;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Counts;

/// <summary>Counts of the commits that have written each entity, kept as a <see cref="CommitCount"/> for each in the given store.</summary>
public sealed class StoreCommitCounts(IStore<CommitCount> store) : ICommitCounts
{
    public Task<long> Count<T>() =>
        store.Entity(
            CountId(typeof(T))
        ).Match(stored => stored.Entity.Count, _ => 0L);

    public async Task Raise(IReadOnlyCollection<Type> entities)
    {
        var storedCounts = new List<StoredCount>();
        foreach (var named in
            entities.GroupBy(CountId)
        )
            storedCounts.Add(
                new StoredCount(
                    named.Key,
                    named.Count(),
                    await store.Entity(named.Key)
                )
            );
        // The write rests on the counts it raised, so a count that moves meanwhile refuses it.
        if (storedCounts.Count > 0)
            await store.Write(
                Raised(storedCounts),
                [],
                new Reads(
                    FoundVersions(storedCounts),
                    AbsentIds(storedCounts)
                )
            );
    }

    /// <summary>The id of the count of the entity, the same in every process.</summary>
    private static Guid CountId(Type entity) =>
        new(
            MD5.HashData(
                Encoding.UTF8.GetBytes($"{entity}")
            )
        );

    /// <summary>Each count raised by its raise, a first count where none was stored.</summary>
    private static IReadOnlyCollection<CommitCount> Raised(IEnumerable<StoredCount> counts) =>
        counts.Select(count =>
            count.Stored.Match(
                stored => stored.Entity with { Count = stored.Entity.Count + count.Raise },
                _ => new CommitCount(count.Id, count.Raise)
            )
        ).ToList();

    /// <summary>The version of each stored count, by its id.</summary>
    private static IReadOnlyDictionary<Guid, Guid> FoundVersions(IEnumerable<StoredCount> counts) =>
        counts.SelectMany(count =>
            count.Stored.Match<IEnumerable<KeyValuePair<Guid, Guid>>>(
                stored => [new(stored.Entity.Id, stored.Version)],
                _ => []
            )
        ).ToDictionary();

    /// <summary>The ids of the counts that were never stored.</summary>
    private static IReadOnlyCollection<Guid> AbsentIds(IEnumerable<StoredCount> counts) =>
        counts.SelectMany(count =>
            count.Stored.Match<IEnumerable<Guid>>(
                _ => [],
                _ => [count.Id]
            )
        ).ToList();

    /// <summary>The count stored under the id, or its absence, and what it is raised by.</summary>
    private sealed record StoredCount(Guid Id, int Raise, OneOf<Versioned<CommitCount>, NotFound> Stored);
}
