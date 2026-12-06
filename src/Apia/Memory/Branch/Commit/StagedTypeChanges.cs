using Apia.Identity;
using Apia.Memory.Store;

namespace Apia.Memory.Branch.Commit;

/// <summary>
/// The changes a branch staged for entities of type T; it asks the store once for every id the branch read.
/// </summary>
public sealed class StagedTypeChanges<T>(IStore<T> store, Staged<T> staged) : IStagedChanges
{
    public async Task<IReadOnlyCollection<Changed>> StaleReads()
    {
        // One question for every id read; a branch that read nothing of this type asks nothing.
        var remembered = staged.Read.Keys.Concat(staged.Absent).ToList();
        if (remembered.Count == 0)
            return Array.Empty<Changed>();
        var stored = await store.Versions(remembered);
        // A set names once an id read both at a version and as absent.
        var stale = new HashSet<Guid>();
        foreach (var read in staged.Read)
            if (HasChanged(stored, read.Key, read.Value))
                stale.Add(read.Key);
        foreach (var absent in staged.Absent)
            if (stored.ContainsKey(absent))
                stale.Add(absent);
        return stale.Select(id => new Changed(typeof(T), id)).ToList();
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
            staged.Removed.Where(id => !saved.ContainsKey(id)).ToList());

    /// <summary>Whether saving these and removing those writes anything: a removal of an id saved again writes the save alone.</summary>
    private static bool Writes(IReadOnlyDictionary<Guid, T> saved, IEnumerable<Guid> removed)
        => saved.Count > 0 || removed.Any(id => !saved.ContainsKey(id));

    private static bool HasChanged(IReadOnlyDictionary<Guid, Guid> stored, Guid id, Guid version)
        => !stored.TryGetValue(id, out var found) || found != version;
}
