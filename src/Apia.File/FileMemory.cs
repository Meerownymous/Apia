using Apia;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Memory.Vault;
using Apia.Query;

namespace Apia.File;

/// <summary>
/// A memory holding its entities on disk, one file per entity type: an index of every id at the file's
/// head and one entity's JSON per line after it, so that a read of one entity costs that entity alone.
/// Moving a prototype here is a change of composition and nothing else.
/// <para>
/// Commit atomicity: all or nothing, across entity types as well. Every type a commit touches is
/// written into a file beside its own, and only once all of them are written does the publication
/// move them over the type files, having recorded the moves first. A commit that fails while writing a
/// later type publishes none of the earlier ones, and a run interrupted between two moves is finished
/// by the next one to open the directory.
/// </para>
/// <para>
/// Racing commits: the turn belongs to the directory, held by a lock file as well as a semaphore, so
/// the commits of two memories over one directory and of two processes over it run one after another.
/// A commit holds the turn across the comparison of what its branch read and the write alike, so two
/// commits competing for one entity end as one committed and one stale.
/// </para>
/// <para>
/// Reads take a turn of their own, which they all hold together and which the publication takes alone.
/// A read therefore sees every entity type as one commit left it, before the commit or after it, and it
/// waits for the moves that make a commit visible — see
/// docs/adr/0011-a-read-waits-for-a-publication.md.
/// </para>
/// </summary>
public sealed class FileMemory : IMemory
{
    private const string Turn = ".apia.turn";
    private const string Visible = ".apia.visible";

    private readonly IMemory memory;

    public FileMemory(string directory, IIdentities identities, IOverrides overrides)
    {
        var publication = new SolePublication(
            new DirectoryGuard(directory, Visible, new SemaphoreSlim(1, 1)),
            new FilePublication(directory));
        var stores = new FileStores(
            directory,
            identities,
            publication,
            new SharedDirectoryGuard(directory, Visible));
        var guard = new DirectoryGuard(directory, Turn, new SemaphoreSlim(1, 1));
        memory = new ComposedMemory(
            new StoreVaults(stores),
            new StoreBranches(
                stores,
                identities,
                overrides,
                new QueuedCommitStep(guard, new FileCommitStep(publication, new StoreCommitStep(stores)))),
            overrides);
    }

    public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) => memory.Aggregate(query);

    public Task<T> Projection<T>(IProjectionQuery<T> query) => memory.Projection(query);

    public IVault<T> Vault<T>() => memory.Vault<T>();

    public IBranch Branch() => memory.Branch();
}
