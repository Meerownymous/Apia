using System.Runtime.CompilerServices;
using Apia.File;
using Apia.Memory.Store;

namespace Apia.Tests.Counting;

/// <summary>The given guard, noting how many pieces of work are inside as each one starts, among all guards of one count.</summary>
public sealed class WorkCountNotingGuard(IGuard inner, List<int> flight, StrongBox<int> inside)
    : GuardEnvelope(
        new JoinedGuard(
            inner,
            new LambdaGuard(async work =>
            {
                var entered = Interlocked.Increment(ref inside.Value);
                lock (flight)
                    flight.Add(entered);
                try
                {
                    await work();
                }
                finally
                {
                    Interlocked.Decrement(ref inside.Value);
                }
            })
        )
    )
{
    /// <summary>The given guard, noting how many pieces of work are inside as each one starts.</summary>
    public WorkCountNotingGuard(IGuard inner, List<int> flight)
        : this(
            inner,
            flight,
            new StrongBox<int>()
        )
    {
    }
}
