using OneOf;

namespace Apia;

/// <summary>
/// A commit step the commits of one memory take in turn. The turn is held across the comparison and
/// the write alike, which is what leaves no instant for another commit to pass through, and what makes
/// a commit touching several entity types indivisible as well.
/// </summary>
public sealed class QueuedCommitStep(SemaphoreSlim turn, ICommitStep inner) : ICommitStep
{
    public async Task<OneOf<Committed, Stale>> Outcome(IStagings staged)
    {
        await turn.WaitAsync();
        try
        {
            return await inner.Outcome(staged);
        }
        finally
        {
            turn.Release();
        }
    }
}
