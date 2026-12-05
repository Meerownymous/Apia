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
/// Postgres once those grow expensive; the use cases stay. One entity type takes a specialised store at
/// composition, the seam that replaces it without touching a use case; the memory keeps one transaction, its
/// publication, and every store stages its files there. A blob's raw data lies in a file of its own under
/// <c>contents</c>.
/// </remarks>
public sealed class FileMemory : IMemory
{
    private const string Turn = ".apia.turn";
    private const string Visible = ".apia.visible";
    private const string Contents = "contents";

    private readonly IRecall recall;
    private readonly IBranches branches;

    /// <summary>A memory in which every entity type keeps the file File gives it, keeping no blobs.</summary>
    public FileMemory(string directory, IIdentities identities, IWarps warps)
        : this(directory, identities, warps, new EmptyBlobs(), new EmptyStores<IPublication>())
    {
    }

    /// <summary>A memory in which the given types keep a specialised store, made once in the publication whose files become visible together.</summary>
    public FileMemory(string directory, IIdentities identities, IWarps warps, IStoresIn<IPublication> stores)
        : this(directory, identities, warps, new EmptyBlobs(), stores)
    {
    }

    /// <summary>A memory in which every entity type keeps the file File gives it, keeping blobs of the given blob types.</summary>
    public FileMemory(string directory, IIdentities identities, IWarps warps, IBlobs blobs)
        : this(directory, identities, warps, blobs, new EmptyStores<IPublication>())
    {
    }

    /// <summary>A memory keeping blobs of the given blob types, in which the given types keep a specialised store made once in the publication.</summary>
    public FileMemory(
        string directory, IIdentities identities, IWarps warps, IBlobs blobs, IStoresIn<IPublication> stores)
    {
        var identified = new BlobIdentities(blobs, identities);
        var contents = new FileContents(Path.Combine(directory, Contents));
        var publication = new SolePublication(
            new DirectoryGuard(directory, Visible, new SemaphoreSlim(1, 1)),
            new FilePublication(directory));
        var readers = new SharedDirectoryGuard(directory, Visible);
        var specialised = new SpecialisedStores<IPublication>(
            new FileStores(directory, identified, publication, readers),
            new PublishedStores(stores, readers),
            publication);
        recall = new ComposedRecall(new BlobVaults(blobs, contents, new StoreVaults(specialised)), warps);
        branches = new StoreBranches(
            specialised,
            identified,
            warps,
            blobs,
            contents,
            new QueuedCommitStep(
                new DirectoryGuard(directory, Turn, new SemaphoreSlim(1, 1)),
                new FileCommitStep(publication, new StoreCommitStep(specialised))));
    }

    public IRecall Recall() => recall;

    public IBranches Branches() => branches;
}
