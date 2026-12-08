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
    IStagedContents staged
)
    : IStagings
{
    private readonly Dictionary<Type, object> entries = new();
    private readonly List<IChangesOverStores> types = new();

    public Staged<T> Entries<T>() =>
        entries.TryGetValue(typeof(T), out var touched) ? (Staged<T>)touched : FirstEntries<T>();

    public IReadOnlyCollection<IStagedChanges> Changes(IStores stores) =>
        ChangesOver(
            new BlobStores(blobs, contents, staged, stores)
        );

    /// <summary>The staged changes of every type the branch touches, written over the given stores.</summary>
    private IReadOnlyCollection<IStagedChanges> ChangesOver(IStores stores) =>
        types.Select(entry => entry.Changes(stores))
            .ToList();

    /// <summary>The empty entries of a type the branch touches for the first time, kept from now on.</summary>
    private Staged<T> FirstEntries<T>()
    {
        var created = new Staged<T>(
            new LatestSaved<T>(
                new GivenIdentity<T>(identities)
            ),
            new HashSet<Guid>(),
            new Dictionary<Guid, Guid>(),
            new HashSet<Guid>()
        );
        entries[typeof(T)] = created;
        types.Add(
            new StagedTypeEntries<T>(created)
        );
        return created;
    }
}
