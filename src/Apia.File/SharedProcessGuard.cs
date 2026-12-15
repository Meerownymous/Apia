using System.Runtime.CompilerServices;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>
/// A turn in this process that many callers share; a sole holder waits for them, and whoever arrives behind it
/// waits for it.
/// </summary>
public sealed class SharedProcessGuard : GuardEnvelope
{
    /// <summary>The turn behind the given permits.</summary>
    /// <param name="arrivals">The permit every caller passes on its way in, which a sole holder keeps.</param>
    /// <param name="room">The permit the sharers hold together, which a sole holder takes alone.</param>
    public SharedProcessGuard(SemaphoreSlim arrivals, SemaphoreSlim room)
        : this(
            arrivals,
            room,
            new SemaphoreSlim(1, 1),
            new StrongBox<int>()
        )
    {
    }

    // Keeps the count of the sharers out of the public constructor.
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

    /// <summary>The entry of one more sharer, the first of them taking the room.</summary>
    private static async Task Entered(
        SemaphoreSlim arrivals, SemaphoreSlim room, SemaphoreSlim counting, StrongBox<int> sharers
    )
    {
        // A sole holder keeps the arrivals, so a sharer that comes after it waits here.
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

    /// <summary>The exit of one sharer, the last of them giving the room back.</summary>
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
