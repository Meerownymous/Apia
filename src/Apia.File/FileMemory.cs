using Apia.Blobs;
using Apia.Composition;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Memory.Entities;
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
/// the state its All and Matching stream by their first entity, and commits go out while the rest streams. Lay a
/// <see cref="BlobMemory{TDetails}"/> around it to keep blobs.
/// </remarks>
public sealed class FileMemory : MemoryEnvelope
{
    private const string Turn = ".apia.turn";
    private const string Visible = ".apia.visible";

    /// <summary>A memory of the identified types under the directory, whose queries all answer by their own implementation.</summary>
    public FileMemory(string directory, params IIdentities[] identities)
        : this(
            directory,
            new JoinedIdentities(identities),
            new EmptyWarps()
        )
    {
    }

    /// <summary>A memory in which every entity type keeps the file File gives it.</summary>
    public FileMemory(string directory, IIdentities identities, IWarps warps)
        : this(directory, identities, warps, new EmptyStores<IStagedFiles>())
    {
    }

    /// <summary>A memory in which the given types keep a specialised store, made once, staging into the files that become visible together.</summary>
    public FileMemory(string directory, IIdentities identities, IWarps warps, IStoresPerCommit<IStagedFiles> stores)
        : base(() => Composed(directory, identities, warps, stores))
    {
    }

    /// <summary>The memory under the directory, whose files a commit publishes together.</summary>
    private static IMemory Composed(
        string directory,
        IIdentities identities,
        IWarps warps,
        IStoresPerCommit<IStagedFiles> stores
    )
    {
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
            new FileStores(directory, identities, staged, readers),
            new PublicationFinishingStores(stores, readers),
            staged
        );
        return new AsMemory(
            new AsRecall(
                new AllStoredEntities(specialised),
                warps
            ),
            new StoreBranches(
                specialised,
                identities,
                warps,
                new TurnTakingCommitStep(
                    new DirectoryGuard(
                        directory,
                        Turn,
                        new SemaphoreSlim(1, 1)
                    ),
                    new FileCommitStep(
                        staged,
                        new StoreCommitStep(specialised)
                    )
                )
            )
        );
    }
}
