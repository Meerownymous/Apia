using Apia.Memory.Store;

namespace Apia.Tests.Counting;

/// <summary>The given guard, noting how many pieces of work are inside as each one starts.</summary>
public sealed class WorkCountNotingGuard(IGuard inner, List<int> flight) : IGuard
{
    private int inside;

    public Task<TOutcome> Run<TOutcome>(Func<Task<TOutcome>> work) =>
        inner.Run(async () =>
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
