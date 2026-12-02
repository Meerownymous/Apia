namespace Apia;

/// <summary>The changes a branch staged for entities of type T.</summary>
public sealed class StagedChanges<T>(IEntityStore<T> store, Staged<T> staged, IIdentity<T> identity)
    : IStagedChanges where T : notnull
{
    public async Task<IReadOnlyCollection<Changed>> StaleReads()
    {
        // Every id the branch read is asked for in one question, so that the comparison costs the
        // store one parse or one round trip however many ids a branch remembered. A branch that read
        // nothing of this type asks nothing at all.
        var remembered = staged.Read.Keys.Concat(staged.Absent).ToList();
        if (remembered.Count == 0)
            return Array.Empty<Changed>();
        var stored = await store.Versions(remembered);
        // A branch can hold both memories of one id — read at a version and read as absent, in either
        // order — and both can answer stale at once. Collecting ids rather than appending to a list of
        // outcomes is what keeps such an id named once.
        var stale = new HashSet<Guid>();
        foreach (var read in staged.Read)
            if (HasChanged(stored, read.Key, read.Value))
                stale.Add(read.Key);
        foreach (var absent in staged.Absent)
            if (stored.ContainsKey(absent))
                stale.Add(absent);
        return stale.Select(id => new Changed(typeof(T), id)).ToList();
    }

    public IResolvedChanges Resolution() => Resolution(new LatestSaved<T>(staged, identity).Entities());

    private IResolvedChanges Resolution(IReadOnlyDictionary<Guid, T> saved)
        => new ResolvedChanges<T>(
            store,
            saved.Values.ToList(),
            staged.Removed.Where(id => !saved.ContainsKey(id)).ToList());

    private static bool HasChanged(IReadOnlyDictionary<Guid, Guid> stored, Guid id, Guid version)
        => !stored.TryGetValue(id, out var found) || found != version;
}
