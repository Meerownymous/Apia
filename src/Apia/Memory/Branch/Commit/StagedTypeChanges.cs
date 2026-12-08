using Apia.Memory.Store;

namespace Apia.Memory.Branch.Commit;

/// <summary>
/// The changes a branch staged for entities of type T; it asks the store once for every id the branch read, and
/// its writing stands on those reads.
/// </summary>
public sealed class StagedTypeChanges<T>(IStore<T> store, IStagedEntries<T> staged) : IStagedChanges
{
    public async Task<IReadOnlyCollection<Changed>> StaleReads()
    {
        // One question for every id read; a branch that read nothing of this type asks nothing.
        var asked = new ReadIds(staged.Reads());
        return asked.Count == 0
            ? Array.Empty<Changed>()
            : new MovedReads(
                staged.Reads(),
                await store.Versions(asked)
            )
                .Select(id => new Changed(typeof(T), id))
                .ToList();
    }

    public IReadOnlyCollection<Changed> Writes() => Changes(staged.Writes());

    public IWriting Resolution() => Resolution(staged.Writes());

    /// <summary>Every id these staged writes touch, saved or removed, once.</summary>
    private static IReadOnlyCollection<Changed> Changes(StagedWrites<T> writes) =>
        writes.Saved.Keys
            .Union(writes.Removed)
            .Select(id => new Changed(typeof(T), id))
            .ToList();

    private IWriting Resolution(StagedWrites<T> writes) =>
        new ResolvedChanges<T>(
            store,
            writes.Saved.Values.ToList(),
            writes.Removed.Where(id => !writes.Saved.ContainsKey(id))
                .ToList(),
            staged.Reads()
        );
}
