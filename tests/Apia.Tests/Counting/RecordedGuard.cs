using Apia.Memory.Store;

namespace Apia.Tests.Counting;

/// <summary>The guard beneath it, recording how many pieces of work are inside as each one starts.</summary>
public sealed class RecordedGuard(IGuard inner, List<int> flight) : IGuard
{
    private int inside;

    public Task<TOutcome> Outcome<TOutcome>(Func<Task<TOutcome>> work) =>
        inner.Outcome(async () =>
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
