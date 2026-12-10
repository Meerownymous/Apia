using Apia.Blobs;
using Apia.Composition;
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
/// Memories over one directory take turns. A commit is all or nothing across entity types: it appends the
/// entities it changed to the directory's log as one frame and flushes it to the disk once, and the log is
/// merged into the types' files every few hundred changes. The bytes of what a commit replaced or deleted are
/// overwritten once no stream reads a state that named them. A read sees the state before or after a commit.
/// Each type lives in <c>&lt;Type&gt;.index</c> and its bodies, so a point read and a commit stay cheap as the
/// type grows, and All and Matching stream the whole type from one state while commits go ahead. A directory an earlier
/// version of this backend wrote throws InvalidOperationException. Move to Postgres once those grow expensive; the use cases stay. One entity type
/// takes a specialised store at composition, the seam that replaces it without touching a use case; the memory
/// keeps one set of staged files, and every store stages its files there. A specialised store takes
/// the state its All and Matching stream by their first entity, and commits go out while the rest streams. A
/// blob's raw data lies in a file of its own under <c>contents</c>.
/// </remarks>
public sealed class FileMemory : MemoryEnvelope
{
    private const string Turn = ".apia.turn";
    private const string Visible = ".apia.visible";
    private const string Contents = "contents";

    // Commits take turns, so one record for each type serves them all.
    private const int Spread = 1;

    /// <summary>A memory of the identified types under the directory, whose queries all answer by their own implementation, keeping no blobs.</summary>
    public FileMemory(string directory, params IIdentities[] identities)
        : this(
            directory,
            new JoinedIdentities(identities),
            new EmptyWarps()
        )
    {
    }

    /// <summary>A memory in which every entity type keeps the file File gives it, keeping no blobs.</summary>
    public FileMemory(string directory, IIdentities identities, IWarps warps)
        : this(directory, identities, warps, new EmptyBlobs(), new EmptyStores<IStagedFiles>())
    {
    }

    /// <summary>A memory in which the given types keep a specialised store, made once, staging into the files that become visible together.</summary>
    public FileMemory(string directory, IIdentities identities, IWarps warps, IStoresPerCommit<IStagedFiles> stores)
        : this(directory, identities, warps, new EmptyBlobs(), stores)
    {
    }

    /// <summary>A memory in which every entity type keeps the file File gives it, keeping blobs of the given blob types.</summary>
    public FileMemory(string directory, IIdentities identities, IWarps warps, IBlobs blobs)
        : this(directory, identities, warps, blobs, new EmptyStores<IStagedFiles>())
    {
    }

    /// <summary>A memory keeping blobs of the given blob types, in which the given types keep a specialised store made once, staging into the memory's staged files.</summary>
    public FileMemory(
        string directory,
        IIdentities identities,
        IWarps warps,
        IBlobs blobs,
        IStoresPerCommit<IStagedFiles> stores
    )
        : base(() =>
            Composed(
                directory,
                identities,
                warps,
                blobs,
                stores
            )
        )
    {
    }

    /// <summary>
    /// A memory keeping blobs of the given blob types with their raw data in the given contents, an object store as
    /// well, in which the given types keep a specialised store made once, staging into the memory's staged files.
    /// </summary>
    public FileMemory(
        string directory,
        IIdentities identities,
        IWarps warps,
        IBlobs blobs,
        IContents contents,
        IStoresPerCommit<IStagedFiles> stores
    )
        : base(() =>
            Composed(
                directory,
                identities,
                warps,
                blobs,
                contents,
                stores
            )
        )
    {
    }

    /// <summary>The memory under the directory, keeping the raw data of its blobs in the directory's contents.</summary>
    private static IMemory Composed(
        string directory,
        IIdentities identities,
        IWarps warps,
        IBlobs blobs,
        IStoresPerCommit<IStagedFiles> stores
    ) =>
        Composed(
            directory,
            identities,
            warps,
            blobs,
            new FileContents(
                Path.Combine(directory, Contents)
            ),
            stores
        );

    /// <summary>The memory under the directory, whose files a commit publishes together.</summary>
    private static IMemory Composed(
        string directory,
        IIdentities identities,
        IWarps warps,
        IBlobs blobs,
        IContents contents,
        IStoresPerCommit<IStagedFiles> stores
    )
    {
        var identified = new BlobIdentities(blobs, identities);
        var staged = new DirectoryStagedFiles(
            directory,
            new DirectoryGuard(
                directory,
                Visible,
                new SemaphoreSlim(1, 1)
            ),
            new FileCommitLog(directory)
        );
        var readers = new SharedDirectoryGuard(directory, Visible);
        var specialised = new SpecialisedStores<IStagedFiles>(
            new FileStores(directory, identified, staged, readers),
            new PublishedStores(stores, readers),
            staged
        );
        return new AsMemory(
            new AsRecall(
                new BlobVaults(
                    blobs,
                    contents,
                    new StoreVaults(specialised)
                ),
                warps
            ),
            new StoreBranches(
                specialised,
                identified,
                warps,
                blobs,
                contents,
                new QueuedCommitStep(
                    new DirectoryGuard(
                        directory,
                        Turn,
                        new SemaphoreSlim(1, 1)
                    ),
                    new FileCommitStep(
                        staged,
                        new QuestionVerifyingCommitStep(
                            specialised,
                            Spread,
                            new TypeRecordingCommitStep(
                                specialised,
                                Spread,
                                new StoreCommitStep(specialised)
                            )
                        )
                    )
                )
            )
        );
    }
}
