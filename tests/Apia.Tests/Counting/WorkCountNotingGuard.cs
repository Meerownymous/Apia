using System.Runtime.CompilerServices;
using Apia.File;
using Apia.Memory.Store;

namespace Apia.Tests.Counting;

/// <summary>The given guard, which notes how many pieces of work run when a new one starts.</summary>
// Guards with the same count add up their work.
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
    /// <summary>The given guard, with a count of its own.</summary>
    public WorkCountNotingGuard(IGuard inner, List<int> notedCounts)
        : this(
            inner,
            notedCounts,
            new StrongBox<int>()
        )
    {
    }
}
