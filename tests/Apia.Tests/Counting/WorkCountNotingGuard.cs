using System.Runtime.CompilerServices;
using Apia.File;
using Apia.Memory.Store;

namespace Apia.Tests.Counting;

/// <summary>Guard that notes how many pieces of work are running when a new one starts.</summary>
// Guards that share a count add up their work.
public sealed class WorkCountNotingGuard(IGuard inner, List<int> notedCounts, StrongBox<int> insideCount)
    : GuardEnvelope(
        new JoinedGuard(
            inner,
            new LambdaGuard(async work =>
            {
                var entered = Interlocked.Increment(ref insideCount.Value);
                lock (notedCounts)
                    notedCounts.Add(entered);
                try
                {
                    await work();
                }
                finally
                {
                    Interlocked.Decrement(ref insideCount.Value);
                }
            })
        )
    )
{
    /// <summary>Guard with its own count.</summary>
    public WorkCountNotingGuard(IGuard inner, List<int> notedCounts)
        : this(
            inner,
            notedCounts,
            new StrongBox<int>()
        )
    {
    }
}
