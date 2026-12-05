using Apia.Memory.Store;

namespace Apia.Tests.Counting;

/// <summary>
/// What the one beneath it takes, taken and given back exactly as that one takes it, with the number
/// holding it at the instant each piece of work starts written into the given list, so a suite can say
/// how many a composition runs at once.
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
