using Apia;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>
/// A publication whose moves go out while nothing is reading the directory, and which finishes an
/// earlier run's moves the same way. Both take a turn of their own, alone; every read of the directory
/// takes that same turn together with every other read. A read therefore waits for the moves of a
/// commit alone, where the serialising of a whole entity type and the flush to disk come before them,
/// and still never falls between the moves of one commit.
/// </summary>
public sealed class SolePublication(IGuard turn, IPublication inner) : IPublication
{
    public void Stage(PendingMove move) => inner.Stage(move);

    public Task Publish() => turn.Outcome(async () => await Published(inner.Publish()));

    public Task Discard() => inner.Discard();

    // Asked first, so that the turn finishing a publication needs is taken where there is one to finish.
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
