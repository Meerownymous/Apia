using Apia.File;
using Apia.Memory.Store;

namespace Apia.Tests.File;

/// <summary>A change set that has written the file kept and staged the erasure of its second word.</summary>
public sealed class ErasingChangeSet : FileChangeSetEnvelope
{
    /// <summary>The change set of the directory, erasing in a turn of its own.</summary>
    public ErasingChangeSet(string directory)
        : this(
            directory,
            new ProcessGuard(
                new SemaphoreSlim(1, 1)
            )
        )
    {
    }

    /// <summary>The change set of the directory, erasing in the turn of the given guard.</summary>
    public ErasingChangeSet(string directory, IGuard visible)
        : this(
            new Lazy<IFileChangeSet>(() => Staged(directory, visible))
        )
    {
    }

    private ErasingChangeSet(Lazy<IFileChangeSet> inner)
        : base(
            steps => inner.Value.Stage(steps),
            () => inner.Value.Publish(),
            () => inner.Value.Discard(),
            () => inner.Value.Resume(),
            () => inner.Value.LogState()
        )
    {
    }

    private static IFileChangeSet Staged(string directory, IGuard visible)
    {
        var keptPath = Path.Combine(directory, "kept");
        System.IO.File.WriteAllText(keptPath, "visible secret");
        var changeSet = new DirectoryFileChangeSet(
            directory,
            visible,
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
