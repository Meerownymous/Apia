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

    public async Task Raise<T>()
    {
        var id = CountId(typeof(T));
        var found = await store.Entity(id);
        // The write rests on the count it raised, so a count that moves meanwhile refuses it.
        await store.Write(
            [
                Raised(id, found)
            ],
            [],
            FoundReads(id, found)
        );
    }

    /// <summary>The id of the count of the entity, the same in every process.</summary>
    private static Guid CountId(Type entity) =>
        new(
            MD5.HashData(
                Encoding.UTF8.GetBytes($"{entity}")
            )
        );

    /// <summary>The count found under the id, raised by one, or a first count where none was stored.</summary>
    private static CommitCount Raised(Guid id, OneOf<Versioned<CommitCount>, NotFound> found) =>
        found.Match(
            stored => stored.Entity with { Count = stored.Entity.Count + 1 },
            _ => new CommitCount(id, 1)
        );

    /// <summary>The read of the count under the id: its version where it was stored, its absence otherwise.</summary>
    private static Reads FoundReads(Guid id, OneOf<Versioned<CommitCount>, NotFound> found) =>
        found.Match(
            stored => new Reads(new Dictionary<Guid, Guid> { [id] = stored.Version }, []),
            _ => new Reads(new Dictionary<Guid, Guid>(), [id])
        );
}
