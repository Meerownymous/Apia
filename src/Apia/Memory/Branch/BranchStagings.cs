using Apia.Blobs;
using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>
/// The staged changes of one branch, one entry per entity type the branch touches, a blob type's written
/// over the given contents; a use case stages through <see cref="IBranch"/>.
/// </summary>
public sealed class BranchStagings(
    IIdentities identities,
    IBlobs blobs,
    IContents contents,
    IStagedContents staged)
    : IStagings
{
    private readonly Dictionary<Type, object> entries = new();
    private readonly List<IChangesOverStores> types = new();

    public Staged<T> Entries<T>()
    {
        if (entries.TryGetValue(typeof(T), out var touched))
            return (Staged<T>)touched;
        var created = new Staged<T>(
            new LatestSaved<T>(new GivenIdentity<T>(identities)),
            new HashSet<Guid>(),
            new Dictionary<Guid, Guid>(),
            new HashSet<Guid>());
        entries[typeof(T)] = created;
        types.Add(new StagedTypeEntries<T>(created));
        return created;
    }

    public IReadOnlyCollection<IStagedChanges> Changes(IStores stores)
        => types.Select(entry => entry.Changes(new BlobStores(blobs, contents, staged, stores))).ToList();
}
