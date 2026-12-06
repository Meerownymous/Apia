using Apia.Memory.Store;

namespace Apia.Memory.Branch.Commit;

/// <summary>
/// The changes a branch staged for entities of type T; it asks the store once for every id the branch read, and
/// its writing stands on those reads.
/// </summary>
public sealed class StagedTypeChanges<T>(IStore<T> store, Staged<T> staged) : IStagedChanges
{
    public async Task<IReadOnlyCollection<Changed>> StaleReads()
    {
        // One question for every id read; a branch that read nothing of this type asks nothing.
        var asked = new ReadIds(Read());
        return asked.Count == 0
            ? Array.Empty<Changed>()
            : new MovedReads(Read(), await store.Versions(asked))
                .Select(id => new Changed(typeof(T), id))
                .ToList();
    }

    public IWriting Resolution() => Resolution(staged.Latest.Entities());

    public IReadOnlyCollection<Type> WrittenTypes()
        => Writes(staged.Latest.Entities(), staged.Removed)
            ? new[] { typeof(T) }
            : Array.Empty<Type>();

    private IWriting Resolution(IReadOnlyDictionary<Guid, T> saved)
        => new ResolvedChanges<T>(
            store,
            saved.Values.ToList(),
            staged.Removed.Where(id => !saved.ContainsKey(id)).ToList(),
            Read());

    /// <summary>Whether saving these and removing those writes anything: a removal of an id saved again writes the save alone.</summary>
    private static bool Writes(IReadOnlyDictionary<Guid, T> saved, IEnumerable<Guid> removed)
        => saved.Count > 0 || removed.Any(id => !saved.ContainsKey(id));

    /// <summary>What the branch read of this type, at a version or as absent.</summary>
    private Reads Read() => new(staged.Read, staged.Absent);
}
