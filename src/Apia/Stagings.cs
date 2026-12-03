namespace Apia;

/// <summary>The staged changes of one branch, each entity type kept until a commit names the stores.</summary>
public sealed class Stagings(IIdentities identities) : IStagings
{
    private readonly Dictionary<Type, object> entries = new();
    private readonly List<IStagedEntries> staged = new();

    public Staged<T> Entries<T>() where T : notnull
    {
        if (entries.TryGetValue(typeof(T), out var touched))
            return (Staged<T>)touched;
        var created = new Staged<T>(
            new LatestSaved<T>(new GivenIdentity<T>(identities)),
            new HashSet<Guid>(),
            new Dictionary<Guid, Guid>(),
            new HashSet<Guid>());
        entries[typeof(T)] = created;
        staged.Add(new StagedTypeEntries<T>(created));
        return created;
    }

    public IReadOnlyCollection<IStagedChanges> Changes(IStores stores)
        => staged.Select(entry => entry.Changes(stores)).ToList();
}
