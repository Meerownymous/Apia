using System.Security.Cryptography;
using System.Text;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Counts;

/// <summary>Commit counts in a store, one <see cref="CommitCount"/> for each kind of entity.</summary>
public sealed class StoreCommitCounts(IStore<CommitCount> store) : ICommitCounts
{
    public Task<long> Count<T>() =>
        store.Entity(
            StableCountId(typeof(T))
        ).Match(stored => stored.Entity.Count, _ => 0L);

    public async Task Raise<T>()
    {
        var id = StableCountId(typeof(T));
        var found = await store.Entity(id);
        // The write depends on the count just read, so it is refused if another commit raises that count meanwhile.
        await store.Write(
            [
                Incremented(id, found)
            ],
            [],
            VersionOrAbsence(id, found)
        );
    }

    private static Guid StableCountId(Type entity) =>
        new(
            MD5.HashData(
                Encoding.UTF8.GetBytes($"{entity}")
            )
        );

    private static CommitCount Incremented(Guid id, OneOf<Versioned<CommitCount>, NotFound> found) =>
        found.Match(
            stored => stored.Entity with { Count = stored.Entity.Count + 1 },
            _ => new CommitCount(id, 1)
        );

    private static Reads VersionOrAbsence(Guid id, OneOf<Versioned<CommitCount>, NotFound> found) =>
        found.Match(
            stored => new Reads(new Dictionary<Guid, Guid> { [id] = stored.Version }, []),
            _ => new Reads(new Dictionary<Guid, Guid>(), [id])
        );
}
