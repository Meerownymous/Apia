using OneOf;

namespace Apia.File;

/// <summary>
/// The given publication, resumed already by whoever reads through it, so Resume completes at once; a store read
/// inside the readers' turn is made in it, since a resume there waits on that very turn.
/// </summary>
public sealed class ResumedPublication(IPublication inner) : IPublication
{
    public void Stage(IEnumerable<OneOf<PendingMove, Erasure, Leftover, SavedEntity, RemovedEntity>> steps) =>
        inner.Stage(steps);

    public Task Publish() => inner.Publish();

    public Task Discard() => inner.Discard();

    public Task Resume() => Task.CompletedTask;

    public Task<LogState> Logged() => inner.Logged();
}
