using System.Runtime.CompilerServices;
using Apia.File;
using Apia.Memory.Store;

namespace Apia.Tests.Counting;

/// <summary>The given guard, noting how many pieces of work are inside as each one starts, among all guards of one count.</summary>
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
    /// <summary>The given guard, noting how many pieces of work are inside as each one starts.</summary>
    public WorkCountNotingGuard(IGuard inner, List<int> notedCounts)
        : this(
            inner,
            notedCounts,
            new StrongBox<int>()
        )
    {
    }
}
