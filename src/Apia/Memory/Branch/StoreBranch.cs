using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>
/// A unit of work over the stores of one backend. Reads and staging happen over the stores the branch
/// was built on. Comparing what the branch read against the stores and writing its changes belongs to
/// the backend's <see cref="ICommitStep"/>, which keeps the two one step and names the stores it runs
/// them on.
/// </summary>
public sealed class StoreBranch(
    IStores stores,
    IIdentities identities,
    IOverrides overrides,
    IBranches branches,
    ICommitStep step)
    : IBranch
{
    private readonly IStagings stagings = new BranchStagings(identities);

    public IMemory Memory()
        => new ComposedMemory(new StagedVaults(stores, stagings, identities), branches, overrides);

    public Task Save<T>(T entity)
    {
        stagings.Entries<T>().Saved.Add(entity);
        return Task.CompletedTask;
    }

    public Task Delete<T>(Guid id)
    {
        Remove(stagings.Entries<T>(), new GivenIdentity<T>(identities), id);
        return Task.CompletedTask;
    }

    public Task<OneOf<Committed, Stale>> Commit() => step.Outcome(stagings);

    private static void Remove<T>(Staged<T> staged, IIdentity<T> identity, Guid id)
    {
        staged.Saved.RemoveAll(entity => identity.Of(entity) == id);
        staged.Removed.Add(id);
    }
}
