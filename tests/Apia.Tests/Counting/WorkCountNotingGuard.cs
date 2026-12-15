using System.Runtime.CompilerServices;
using Apia.File;
using Apia.Memory.Store;

namespace Apia.Tests.Counting;

/// <summary>The given guard, noting how many pieces of work are inside as each one starts.</summary>
public sealed class WorkCountNotingGuard : GuardEnvelope
{
    /// <summary>The given guard, its counts noted into the flight.</summary>
    public WorkCountNotingGuard(IGuard inner, List<int> flight) : this(inner, flight, new StrongBox<int>())
    {
    }

    private WorkCountNotingGuard(IGuard inner, List<int> flight, StrongBox<int> inside)
        : base(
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
    }
}
