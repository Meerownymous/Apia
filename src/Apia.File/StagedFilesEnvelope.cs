using OneOf;

namespace Apia.File;

/// <summary>Staged files that answer as the ones given.</summary>
public abstract class StagedFilesEnvelope(IStagedFiles inner) : IStagedFiles
{
    public void Stage(IEnumerable<OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>> steps) => inner.Stage(steps);

    public Task Publish() => inner.Publish();

    public Task Discard() => inner.Discard();

    public Task Resume() => inner.Resume();

    public Task<LogState> LogState() => inner.LogState();
}
