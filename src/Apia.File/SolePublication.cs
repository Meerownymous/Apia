using OneOf;
using Apia;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>
/// A publication that holds the directory alone against readers while it goes out or finishes an earlier run.
/// </summary>
public sealed class SolePublication(IGuard turn, IPublication inner) : IPublication
{
    public void Stage(OneOf<PendingMove, Erasure, Leftover> step) => inner.Stage(step);

    public Task Publish() => turn.Outcome(async () => await Published(inner.Publish()));

    public Task Discard() => inner.Discard();

    // The turn is taken only where there is a publication to finish.
    public Task Resume()
        => inner.Unfinished()
            ? turn.Outcome(async () => await Published(inner.Resume()))
            : Task.CompletedTask;

    public bool Unfinished() => inner.Unfinished();

    private static async Task<Written> Published(Task moves)
    {
        await moves;
        return new Written();
    }
}
