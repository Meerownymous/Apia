using Apia.Memory.Store;

namespace Apia.Tests.Counting;

/// <summary>
/// A turn writing into the given list how many pieces of work it held at the instant each one of them
/// started, so a suite can say how many a composition runs at once.
/// </summary>
public sealed class RecordedGuard(IGuard inner, List<int> flight) : IGuard
{
    private int inside;

    public Task<TOutcome> Outcome<TOutcome>(Func<Task<TOutcome>> work)
        => inner.Outcome(async () =>
        {
            var entered = Interlocked.Increment(ref inside);
            lock (flight)
                flight.Add(entered);
            try
            {
                return await work();
            }
            finally
            {
                Interlocked.Decrement(ref inside);
            }
        });
}
