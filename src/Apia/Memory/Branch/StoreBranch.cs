using Apia.Blobs;
using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>
/// A unit of work over the stores of one backend, committing through that backend's <see cref="ICommitStep"/>;
/// a memory hands it out through <c>Branches()</c>. A blob's raw data goes into the contents as the blob is
/// saved, and the commit's outcome keeps or removes it.
/// </summary>
public sealed class StoreBranch : IBranch
{
    private readonly IStores stores;
    private readonly IIdentities identities;
    private readonly IWarps warps;
    private readonly IBlobs blobs;
    private readonly IContents contents;
    private readonly ICommitStep step;
    private readonly IStagedContents staged;
    private readonly IStagings stagings;

    /// <summary>A unit of work over the given stores, staging raw data in the given contents and committing through the given step.</summary>
    public StoreBranch(
        IStores stores,
        IIdentities identities,
        IWarps warps,
        IBlobs blobs,
        IContents contents,
        ICommitStep step
    )
    {
        this.stores = stores;
        this.identities = identities;
        this.warps = warps;
        this.blobs = blobs;
        this.contents = contents;
        this.step = step;
        staged = new BranchContents(contents);
        stagings = new BranchStagings(identities, blobs, contents, staged);
    }

    public IRecall Recall() =>
        new ComposedRecall(
            new StagedVaults(
                new BlobStores(blobs, contents, staged, stores),
                stagings,
                identities
            ),
            warps
        );

    public async Task Save<T>(T entity) =>
        stagings.Entries<T>().Latest
            .Hold(
                await Staged(entity)
            );

    public Task Delete<T>(Guid id)
    {
        Remove(stagings.Entries<T>(), id);
        return Task.CompletedTask;
    }

    public async Task<OneOf<Committed, Stale>> Commit()
    {
        var outcome = await Outcome();
        // Settled after the outcome is known, so tidying up after a commit that went through never undoes it.
        await outcome.Match(_ => staged.Keep(), _ => staged.Discard());
        return outcome;
    }

    /// <summary>The commit step's outcome; a commit that throws removes the raw data this branch staged.</summary>
    private async Task<OneOf<Committed, Stale>> Outcome()
    {
        try
        {
            return await step.Outcome(stagings);
        }
        catch
        {
            await staged.Discard();
            throw;
        }
    }

    /// <summary>The entity as the branch holds it, a blob's raw data staged in the contents first.</summary>
    private Task<T> Staged<T>(T entity) =>
        blobs.Type<T>()
            .Match(
                type => type.Staged(entity, staged),
                _ => Task.FromResult(entity)
            );

    private static void Remove<T>(Staged<T> staged, Guid id)
    {
        staged.Latest.Drop(id);
        staged.Removed.Add(id);
    }
}
