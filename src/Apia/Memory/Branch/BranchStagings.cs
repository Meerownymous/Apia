using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>
/// The staged changes and questions of one branch, one entry per entity type the branch touches; a use case stages
/// and asks through <see cref="IBranch"/>.
/// </summary>
public sealed class BranchStagings(IIdentities identities) : IStagings
{
    private readonly Dictionary<Type, object> entries = new();
    private readonly List<IChangesOverStores> staged = new();
    private readonly List<IQuestion> questions = new();

    public Staged<T> Entries<T>() =>
        entries.TryGetValue(typeof(T), out var touched) ? (Staged<T>)touched : FirstEntries<T>();

    public IReadOnlyCollection<IStagedChanges> Changes(IStores stores) =>
        staged.Select(entry => entry.Changes(stores))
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
        staged.Add(
            new StagedTypeEntries<T>(created)
        );
        return created;
    }

    public IReadOnlyCollection<IQuestion> Questions() => questions;

    public void Remember(IQuestion question) => questions.Add(question);

    public IStagings Snapshot()
    {
        var copy = new BranchStagings(identities);
        foreach (var entry in staged)
            entry.StageInto(copy);
        return copy;
    }
}
