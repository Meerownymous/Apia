using System.Security.Cryptography;
using System.Text;
using Apia;

namespace Apia.Memory.Store;

/// <summary>Counts of the commits that have written each entity, kept as a <see cref="CommitCount"/> for each in the given store.</summary>
public sealed class StoreCommitCounts(IStore<CommitCount> store) : ICommitCounts
{
    public Task<long> Count<T>() =>
        store.Entity(
            CountId(typeof(T))
        ).Match(stored => stored.Entity.Count, _ => 0L);

    public async Task Raise(IReadOnlyCollection<Type> entities)
    {
        var foundVersions = new Dictionary<Guid, Guid>();
        var absentIds = new List<Guid>();
        var raised = new List<CommitCount>();
        foreach (var id in
            entities.Select(CountId)
                .Distinct()
        )
            raised.Add(
                await store.Entity(id)
                    .Match(
                        stored => Raised(stored, foundVersions),
                        _ => FirstCount(id, absentIds)
                    )
            );
        // The write rests on the counts it raised, so a count that moves meanwhile refuses it.
        if (raised.Count > 0)
            await store.Write(
                raised,
                [],
                new Reads(foundVersions, absentIds)
            );
    }

    /// <summary>The id of the count of the entity, the same in every process.</summary>
    private static Guid CountId(Type entity) =>
        new(
            MD5.HashData(
                Encoding.UTF8.GetBytes($"{entity}")
            )
        );

    /// <summary>The stored count raised by one, its version noted among the found versions.</summary>
    private static CommitCount Raised(Versioned<CommitCount> stored, IDictionary<Guid, Guid> foundVersions)
    {
        foundVersions[stored.Entity.Id] = stored.Version;
        return stored.Entity with { Count = stored.Entity.Count + 1 };
    }

    /// <summary>The first count under the id, its absence noted.</summary>
    private static CommitCount FirstCount(Guid id, ICollection<Guid> absentIds)
    {
        absentIds.Add(id);
        return new CommitCount(id, 1);
    }
}
