using OneOf;

namespace Apia.File;

/// <summary>The given staged files as already resumed: Resume completes at once.</summary>
public sealed class ResumedStagedFiles(IStagedFiles inner) : IStagedFiles
{
    public void Stage(IEnumerable<OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>> steps) =>
        inner.Stage(steps);

    public Task Publish() => inner.Publish();

    public Task Discard() => inner.Discard();

    public Task Resume() => Task.CompletedTask;

    public Task<LogState> LogState() => inner.LogState();
}
