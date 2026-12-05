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
/// A memory for a single process keeping its entities in files under one directory, for small apps,
/// command-line tools, development and offline use.
/// </summary>
/// <remarks>
/// Memories over one directory take turns. A commit is all or nothing across entity types and writes only the
/// entities it changed, and a read sees the state before or after a commit. Each type lives in
/// <c>&lt;Type&gt;.index</c> and <c>&lt;Type&gt;.bodies</c>, so a point read and a commit stay cheap as the type
/// grows, and All and Matching read the whole type. A directory an earlier version of this backend wrote throws
/// InvalidOperationException. Move to Postgres once those grow expensive; the use cases stay.
/// </remarks>
public sealed class FileMemory : IMemory
{
    private const string Turn = ".apia.turn";
    private const string Visible = ".apia.visible";

    private readonly IRecall recall;
    private readonly IBranches branches;

    /// <summary>A memory over the files of the given directory.</summary>
    public FileMemory(string directory, IIdentities identities, IWarps warps)
    {
        var publication = new SolePublication(
            new DirectoryGuard(directory, Visible, new SemaphoreSlim(1, 1)),
            new FilePublication(directory));
        var stores = new FileStores(
            directory,
            identities,
            publication,
            new SharedDirectoryGuard(directory, Visible));
        recall = new ComposedRecall(new StoreVaults(stores), warps);
        branches = new StoreBranches(
            stores,
            identities,
            warps,
            new QueuedCommitStep(
                new DirectoryGuard(directory, Turn, new SemaphoreSlim(1, 1)),
                new FileCommitStep(publication, new StoreCommitStep(stores))));
    }

    public IRecall Recall() => recall;

    public IBranches Branches() => branches;
}
