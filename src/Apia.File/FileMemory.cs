using Apia.Identity;
using Apia.Memory.Blobs;
using Apia.Memory.Blueprints;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Branch;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using Apia.Memory;
using Apia.Query;

namespace Apia.File;

/// <summary>A memory in files under one directory, for a single process.</summary>
/// <remarks>
/// Memories over one directory take turns. A commit is all or nothing whatever entities it writes, and on the disk once it is
/// committed. What a commit replaced or deleted is overwritten. A read sees the state before or after a commit. A point
/// read and a commit stay cheap as the entities grow in number, and All and Matching stream one state of them while
/// commits go ahead. A directory an earlier version wrote throws InvalidOperationException. Entities a given store
/// holds are kept in it, whose All and Matching take the state they stream by their first entity. A blueprint naming
/// a <see cref="BlobFeature"/> keeps blobs.
/// </remarks>
public sealed class FileMemory(
    string directory, IWarps warps, ITargetedStores<IStagedFiles> stores, params IBlueprint[] blueprints
)
    : MemoryEnvelope(
        new BlueprintMemory(
            warps,
            identities => PlainMemory(directory, identities, stores),
            blueprints
        )
    )
{
    private const string TURN_FILE_NAME = ".apia.turn";
    private const string VISIBLE_FILE_NAME = ".apia.visible";

    /// <summary>A memory of the blueprint under the directory, whose queries all answer by their own implementation.</summary>
    public FileMemory(string directory, params IBlueprint[] blueprints)
        : this(directory, new EmptyWarps(), blueprints)
    {
    }

    /// <summary>A memory of the blueprint under the directory, which answers queries through the given warps.</summary>
    public FileMemory(string directory, IWarps warps, params IBlueprint[] blueprints)
        : this(directory, warps, new EmptyTargetedStores<IStagedFiles>(), blueprints)
    {
    }

    /// <summary>The memory under the directory without features and warps.</summary>
    private static IMemory PlainMemory(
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
        var specialisedStores = new OwnAndSpecialisedStores<IStagedFiles>(
            new FileStores(directory, identities, staged, readers),
            new PublicationFinishingTargetedStores(stores, readers),
            staged
        );
        return new AsMemory(
            new AsRecall(
                new AllStoredEntities(specialisedStores)
            ),
            new StoreBranches(
                specialisedStores,
                identities,
                new TurnTakingCommit(
                    new DirectoryGuard(
                        directory,
                        TURN_FILE_NAME,
                        new SemaphoreSlim(1, 1)
                    ),
                    new FilePublishingCommit(
                        staged,
                        new StoreCommit(specialisedStores)
                    )
                )
            )
        );
    }
}
