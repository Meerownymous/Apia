using Apia;
using Apia.Blobs;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Memory.Vault;
using Apia.Query;

namespace Apia.File;

/// <summary>
/// A memory keeping its entities in files under one directory, for small apps, command-line tools, development
/// and offline use.
/// </summary>
/// <remarks>
/// Memories and processes over one directory take turns safely. A commit is atomic across entity types, and a
/// read sees the state before or after a commit. Each type lives in <c>&lt;Type&gt;.entities</c>, so a point
/// read stays cheap as the type grows, and All, Matching and a commit read and write the whole type. Move to
/// Postgres once those grow expensive; the use cases stay. A blob's raw data lies in a file of its own under
/// <c>contents</c>.
/// </remarks>
public sealed class FileMemory : IMemory
{
    private const string Turn = ".apia.turn";
    private const string Visible = ".apia.visible";
    private const string Contents = "contents";

    private readonly IRecall recall;
    private readonly IBranches branches;

    /// <summary>A memory over the files of the given directory, keeping no blobs.</summary>
    public FileMemory(string directory, IIdentities identities, IWarps warps)
        : this(directory, identities, warps, new EmptyBlobs())
    {
    }

    /// <summary>A memory over the files of the given directory, keeping blobs of the given blob types.</summary>
    public FileMemory(string directory, IIdentities identities, IWarps warps, IBlobs blobs)
    {
        var identified = new BlobIdentities(blobs, identities);
        var contents = new FileContents(Path.Combine(directory, Contents));
        var publication = new SolePublication(
            new DirectoryGuard(directory, Visible, new SemaphoreSlim(1, 1)),
            new FilePublication(directory));
        var stores = new FileStores(
            directory,
            identified,
            publication,
            new SharedDirectoryGuard(directory, Visible));
        recall = new ComposedRecall(new BlobVaults(blobs, contents, new StoreVaults(stores)), warps);
        branches = new StoreBranches(
            stores,
            identified,
            warps,
            blobs,
            contents,
            new QueuedCommitStep(
                new DirectoryGuard(directory, Turn, new SemaphoreSlim(1, 1)),
                new FileCommitStep(publication, new StoreCommitStep(stores))));
    }

    public IRecall Recall() => recall;

    public IBranches Branches() => branches;
}
