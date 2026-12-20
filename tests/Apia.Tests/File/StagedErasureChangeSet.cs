using Apia.File;
using Apia.Memory.Store;

namespace Apia.Tests.File;

/// <summary>A change set that has written the file kept and staged the erasure of its second word.</summary>
public sealed class StagedErasureChangeSet : FileChangeSetEnvelope
{
    /// <summary>The change set of the directory, publishing in a turn of its own.</summary>
    public StagedErasureChangeSet(string directory)
        : this(
            directory,
            new ProcessGuard(
                new SemaphoreSlim(1, 1)
            )
        )
    {
    }

    /// <summary>The change set of the directory, publishing in the turn of the given guard.</summary>
    public StagedErasureChangeSet(string directory, IGuard visibilityGuard)
        : this(
            new Lazy<IFileChangeSet>(() => Staged(directory, visibilityGuard))
        )
    {
    }

    private StagedErasureChangeSet(Lazy<IFileChangeSet> inner)
        : base(
            steps => inner.Value.Stage(steps),
            () => inner.Value.Publish(),
            () => inner.Value.Discard(),
            () => inner.Value.Resume(),
            () => inner.Value.LogState()
        )
    {
    }

    private static IFileChangeSet Staged(string directory, IGuard visibilityGuard)
    {
        var keptPath = Path.Combine(directory, "kept");
        System.IO.File.WriteAllText(keptPath, "visible secret");
        var changeSet = new DirectoryFileChangeSet(
            directory,
            visibilityGuard,
            new FileCommitLog(directory)
        );
        changeSet.Stage(
            [
                new Erasure(
                    keptPath,
                    8,
                    6,
                    new Readers(directory, "Kept", 1)
                )
            ]
        );
        return changeSet;
    }
}
