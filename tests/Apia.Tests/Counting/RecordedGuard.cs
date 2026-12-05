using Apia.Memory.Store;

namespace Apia.Tests.Counting;

/// <summary>
/// The one beneath it with counting added: work goes through that one unchanged, and the number of
/// pieces of work inside at the moment each one starts is written into the given list, so a suite can
/// check how many a composition really runs at once.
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
