using System.Runtime.CompilerServices;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>A turn in this process that many callers have at the same time.</summary>
// A caller that needs the turn alone waits for them, and callers that arrive later wait for it.
public sealed class SharedProcessGuard : GuardEnvelope
{
    /// <summary>The turn that uses the given semaphores.</summary>
    public SharedProcessGuard(SemaphoreSlim arrivals, SemaphoreSlim room)
        : this(
            arrivals,
            room,
            new SemaphoreSlim(1, 1),
            new StrongBox<int>()
        )
    {
    }

    // A private constructor, so the count of the callers does not show in the public one.
    private SharedProcessGuard(SemaphoreSlim arrivals, SemaphoreSlim room, SemaphoreSlim counting, StrongBox<int> sharers)
        : base(
            new LambdaGuard(async work =>
            {
                await Entered(arrivals, room, counting, sharers);
                try
                {
                    await work();
                }
                finally
                {
                    await Left(room, counting, sharers);
                }
            })
        )
    {
    }

    /// <summary>Lets one more caller in.</summary>
    // The first one takes the room.
    private static async Task Entered(
        SemaphoreSlim arrivals, SemaphoreSlim room, SemaphoreSlim counting, StrongBox<int> sharers
    )
    {
        // A caller that has the turn alone keeps the arrivals, so later callers wait here.
        await arrivals.WaitAsync();
        arrivals.Release();
        await counting.WaitAsync();
        try
        {
            if (sharers.Value == 0)
                await room.WaitAsync();
            sharers.Value++;
        }
        finally
        {
            counting.Release();
        }
    }

    /// <summary>Lets one caller out.</summary>
    // The last one gives the room back.
    private static async Task Left(SemaphoreSlim room, SemaphoreSlim counting, StrongBox<int> sharers)
    {
        await counting.WaitAsync();
        try
        {
            sharers.Value--;
            if (sharers.Value == 0)
                room.Release();
        }
        finally
        {
            counting.Release();
        }
    }
}
