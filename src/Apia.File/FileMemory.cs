using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Blobs;
using Apia.Memory.Blueprint;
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
/// commits go ahead. A directory an earlier version wrote throws InvalidOperationException. Entities the change staging
/// stores hold are kept there, whose All and Matching take the state they stream by their first entity. A blueprint
/// naming a <see cref="BlobFeature"/> keeps blobs.
/// </remarks>
public sealed class FileMemory(
    string directory, IWarps warps, IChangeStagingStores<IFileChangeSet> changeStagingStores, params IBlueprint[] blueprints
)
    : MemoryEnvelope(
        new ImprintedMemory(
            warps,
            (identities, indexes) => StoreMemory(directory, identities, indexes, changeStagingStores),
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
        : this(directory, warps, new EmptyChangeStagingStores<IFileChangeSet>(), blueprints)
    {
    }

    /// <summary>The memory of the stores under the directory.</summary>
    private static IMemory StoreMemory(
        string directory,
        IIdentities identities,
        IIndexes indexes,
        IChangeStagingStores<IFileChangeSet> changeStagingStores
    )
    {
        var changeSet = new DirectoryFileChangeSet(
            directory,
            new DirectoryGuard(
                directory,
                VISIBLE_FILE_NAME,
                new SemaphoreSlim(1, 1)
            ),
            new FileCommitLog(directory)
        );
        var readers = new SharedDirectoryGuard(directory, VISIBLE_FILE_NAME);
        var stores = new OwnAndAddedStores<IFileChangeSet>(
            new FileStores(directory, identities, indexes, changeSet, readers),
            new PublicationFinishingChangeStagingStores(changeStagingStores, readers),
            changeSet
        );
        var verifyingStores = new IdentityVerifyingStores(identities, stores);
        return new AsMemory(
            new AsRecall(
                new AllStoredEntities(verifyingStores)
            ),
            new StoreBranches(
                verifyingStores,
                identities,
                new TurnTakingCommit(
                    new DirectoryGuard(
                        directory,
                        TURN_FILE_NAME,
                        new SemaphoreSlim(1, 1)
                    ),
                    new FilePublishingCommit(
                        changeSet,
                        new StoreCommit(stores)
                    )
                )
            )
        );
    }
}
