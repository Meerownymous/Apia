using System.Security.Cryptography;
using System.Text;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Counts;

/// <summary>Commit counts that are kept in a store, as one <see cref="CommitCount"/> for each kind of entity.</summary>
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
        // The write depends on the count just read, so it is refused if another commit raises that count meanwhile.
        await store.Write(
            [
                Raised(id, found)
            ],
            [],
            FoundReads(id, found)
        );
    }

    /// <summary>The id of the count for a kind of entity, the same in every process.</summary>
    private static Guid CountId(Type entity) =>
        new(
            MD5.HashData(
                Encoding.UTF8.GetBytes($"{entity}")
            )
        );

    /// <summary>The found count raised by one, or a count of one if there was none.</summary>
    private static CommitCount Raised(Guid id, OneOf<Versioned<CommitCount>, NotFound> found) =>
        found.Match(
            stored => stored.Entity with { Count = stored.Entity.Count + 1 },
            _ => new CommitCount(id, 1)
        );

    /// <summary>The version of the count that was read, or its absence if there was none.</summary>
    private static Reads FoundReads(Guid id, OneOf<Versioned<CommitCount>, NotFound> found) =>
        found.Match(
            stored => new Reads(new Dictionary<Guid, Guid> { [id] = stored.Version }, []),
            _ => new Reads(new Dictionary<Guid, Guid>(), [id])
        );
}
