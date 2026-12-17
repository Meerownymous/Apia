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
        var countRaises = new List<CountRaise>();
        foreach (var named in
            entities.GroupBy(CountId)
        )
            countRaises.Add(
                new CountRaise(
                    named.Key,
                    named.Count(),
                    await store.Entity(named.Key)
                )
            );
        // The write rests on the counts it raised, so a count that moves meanwhile refuses it.
        if (countRaises.Count > 0)
            await store.Write(
                Raised(countRaises),
                [],
                new Reads(
                    FoundVersions(countRaises),
                    AbsentIds(countRaises)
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
    private static IReadOnlyCollection<CommitCount> Raised(IEnumerable<CountRaise> counts) =>
        counts.Select(count =>
            count.Found.Match(
                stored => stored.Entity with { Count = stored.Entity.Count + count.Commits },
                _ => new CommitCount(count.Id, count.Commits)
            )
        ).ToList();

    /// <summary>The version of each stored count, by its id.</summary>
    private static IReadOnlyDictionary<Guid, Guid> FoundVersions(IEnumerable<CountRaise> counts) =>
        counts.SelectMany(count =>
            count.Found.Match<IEnumerable<KeyValuePair<Guid, Guid>>>(
                stored => [new(stored.Entity.Id, stored.Version)],
                _ => []
            )
        ).ToDictionary();

    /// <summary>The ids of the counts that were never stored.</summary>
    private static IReadOnlyCollection<Guid> AbsentIds(IEnumerable<CountRaise> counts) =>
        counts.SelectMany(count =>
            count.Found.Match<IEnumerable<Guid>>(
                _ => [],
                _ => [count.Id]
            )
        ).ToList();

    /// <summary>The count stored under the id, or its absence, and what it is raised by.</summary>
    private sealed record CountRaise(Guid Id, int Commits, OneOf<Versioned<CommitCount>, NotFound> Found);
}
