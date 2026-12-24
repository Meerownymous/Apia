using Apia.Memory.Branch.Questions;
using Xunit;

namespace Apia.Tests.Identity;

/// <summary>The values that results show, by classes looked at once.</summary>
public sealed class ReadableValuesTests
{
    [Fact]
    public void Bytes_AllocatesLessThanHalf_OnceTheClassIsKnown()
    {
        var knowing = new ReadableValues();
        // The first call fills what the runtime keeps for the whole process, so it counts for neither.
        knowing.Bytes(
            new RatedPicture(1, 4),
            (_, _) => Guid.NewGuid()
        );
        var atStart = GC.GetAllocatedBytesForCurrentThread();
        knowing.Bytes(
            new RatedPicture(1, 4),
            (_, _) => Guid.NewGuid()
        );
        var afterKnowing = GC.GetAllocatedBytesForCurrentThread();
        new ReadableValues()
            .Bytes(
                new RatedPicture(1, 4),
                (_, _) => Guid.NewGuid()
            );

        Assert.InRange(
            afterKnowing - atStart,
            0,
            (GC.GetAllocatedBytesForCurrentThread() - afterKnowing) / 2
        );
    }
}
