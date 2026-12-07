using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>
/// The staged changes of one branch, one entry per entity type the branch touches; a use case stages through
/// <see cref="IBranch"/>.
/// </summary>
public sealed class BranchStagings(IIdentities identities) : IStagings
{
    private readonly Dictionary<Type, object> entries = new();
    private readonly List<IChangesOverStores> staged = new();

    public Staged<T> Entries<T>()
    {
        if (entries.TryGetValue(typeof(T), out var touched))
            return (Staged<T>)touched;
        var created = new Staged<T>(
            new LatestSaved<T>(new GivenIdentity<T>(identities)),
            new HashSet<Guid>(),
            new Dictionary<Guid, Guid>(),
            new HashSet<Guid>()
        );
        entries[typeof(T)] = created;
        staged.Add(new StagedTypeEntries<T>(created));
        return created;
    }

    public IReadOnlyCollection<IStagedChanges> Changes(IStores stores)
        => staged.Select(entry => entry.Changes(stores)).ToList();
}
