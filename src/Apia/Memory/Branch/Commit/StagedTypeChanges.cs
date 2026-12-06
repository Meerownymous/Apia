using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>
/// The changes a branch staged for entities of type T; it asks the store once for every id the branch read, in
/// the same step that stages the writing.
/// </summary>
public sealed class StagedTypeChanges<T>(IStore<T> store, Staged<T> staged) : IStagedChanges
{
    public async Task<IReadOnlyCollection<Changed>> StaleReads()
    {
        // One question for every id read; a branch that read nothing of this type asks nothing.
        var remembered = Remembered();
        return remembered.Count == 0
            ? Array.Empty<Changed>()
            : Moved(await store.Versions(remembered));
    }

    public Task<OneOf<Committed, Stale>> Outcome() => Outcome(staged.Latest.Entities());

    /// <summary>The outcome over the saves, resolved first so that an unidentifiable entity throws here.</summary>
    private async Task<OneOf<Committed, Stale>> Outcome(IReadOnlyDictionary<Guid, T> saved)
    {
        var removed = staged.Removed.Where(id => !saved.ContainsKey(id)).ToList();
        var remembered = Remembered();
        // A type the branch only touched asks and stages nothing.
        if (remembered.Count == 0 && saved.Count == 0 && removed.Count == 0)
            return new Committed();
        var stale = Moved(await store.Versions(remembered, saved.Values.ToList(), removed));
        return stale.Count > 0 ? new Stale(stale) : new Committed();
    }

    /// <summary>Every id the branch read, at a version or as absent.</summary>
    private List<Guid> Remembered() => staged.Read.Keys.Concat(staged.Absent).ToList();

    /// <summary>The reads the stored versions contradict, each named once.</summary>
    private IReadOnlyCollection<Changed> Moved(IReadOnlyDictionary<Guid, Guid> stored)
    {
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

    private static bool HasChanged(IReadOnlyDictionary<Guid, Guid> stored, Guid id, Guid version)
        => !stored.TryGetValue(id, out var found) || found != version;
}
