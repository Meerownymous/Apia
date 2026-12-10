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

/// <summary>A memory in files under one directory, for a single process.</summary>
/// <remarks>
/// Memories over one directory take turns. A commit is all or nothing across entity types: it appends the entities it
/// changed to the directory's log as one frame and flushes it to the disk once, and the log is merged into the types'
/// files every few hundred changes. The bytes of what a commit replaced or deleted are overwritten once no stream
/// reads a state that named them. A read sees the state before or after a commit. A point read and a commit stay
/// cheap as a type grows, and All and Matching stream the whole type from one state while commits go ahead. A
/// directory an earlier version wrote throws InvalidOperationException. A type the given stores hold is kept in
/// theirs, whose All and Matching take the state they stream by their first entity. A type whose blueprint names a
/// <see cref="BlobFeature"/> keeps blobs.
/// </remarks>
public sealed class FileMemory(
    string directory, IWarps warps, ITargetedStores<IStagedFiles> stores, params IBlueprints[] types
)
    : MemoryEnvelope(
        new BlueprintMemory(
            warps,
            identities => Plain(directory, identities, stores),
            types
        )
    )
{
    private const string TURN_FILE_NAME = ".apia.turn";
    private const string VISIBLE_FILE_NAME = ".apia.visible";

    /// <summary>A memory of these types under the directory, whose queries all answer by their own implementation.</summary>
    public FileMemory(string directory, params IBlueprints[] types)
        : this(directory, new EmptyWarps(), types)
    {
    }

    /// <summary>A memory of these types under the directory, which answers queries through the given warps.</summary>
    public FileMemory(string directory, IWarps warps, params IBlueprints[] types)
        : this(directory, warps, new EmptyTargetedStores<IStagedFiles>(), types)
    {
    }

    /// <summary>The memory under the directory without features and warps.</summary>
    private static IMemory Plain(
        string directory,
        IIdentities identities,
        ITargetedStores<IStagedFiles> stores
    )
    {
        var staged = new DirectoryStagedFiles(
            directory,
            new DirectoryGuard(
                directory,
                VISIBLE_FILE_NAME,
                new SemaphoreSlim(1, 1)
            ),
            new FileCommitLog(directory)
        );
        var readers = new SharedDirectoryGuard(directory, VISIBLE_FILE_NAME);
        var specialised = new OwnAndSpecialisedStores<IStagedFiles>(
            new FileStores(directory, identities, staged, readers),
            new PublicationFinishingTargetedStores(stores, readers),
            staged
        );
        return new AsMemory(
            new AsRecall(
                new AllStoredEntities(specialised)
            ),
            new StoreBranches(
                specialised,
                identities,
                new AnswerConfirmingCommit(
                    specialised,
                    new TurnTakingCommit(
                        new DirectoryGuard(
                            directory,
                            TURN_FILE_NAME,
                            new SemaphoreSlim(1, 1)
                        ),
                        new FilePublishingCommit(
                            staged,
                            new TypeVersioningCommit(specialised)
                        )
                    )
                )
            )
        );
    }
}
