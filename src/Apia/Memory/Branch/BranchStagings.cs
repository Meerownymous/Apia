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
    private readonly Dictionary<Type, object> touched = new();
    private readonly List<Func<IStores, IStagedChanges>> types = new();

    public IStaging<T> Staging<T>()
    {
        lock (touched)
            return touched.TryGetValue(typeof(T), out var staging) ? (IStaging<T>)staging : FirstStaging<T>();
    }

    public IStagedChanges Changes(IStores stores) =>
        new StagedBranchChanges(
            types.Select(changes => changes(stores))
                .ToList()
        );

    /// <summary>The empty staging of a type the branch touches for the first time, kept from now on.</summary>
    private IStaging<T> FirstStaging<T>()
    {
        var created = new BranchStaging<T>(
            new GivenIdentity<T>(identities)
        );
        touched[typeof(T)] = created;
        types.Add(stores => created.Changes(stores.Store<T>()));
        return created;
    }
}
