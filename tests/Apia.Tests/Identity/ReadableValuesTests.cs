using Apia.Memory.Branch.Questions;
using Xunit;

namespace Apia.Tests.Identity;

/// <summary>Tests that reading the values of a result needs less memory once its class is known.</summary>
public sealed class ReadableValuesTests
{
    [Fact]
    public void Bytes_AllocatesLessThanHalf_OnceTheClassIsKnown()
    {
        var knowing = new ReadableValues();
        // The first call also fills caches of .NET for the whole process, so it is not counted.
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
