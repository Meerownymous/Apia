using Apia.Memory.Branch.Questions;
using Replycate;
using Xunit;

namespace Apia.Tests.Identity;

public sealed class ReadableValuesTests
{
    [Fact]
    public void Bytes_AllocatesLessThanHalf_OnceTheClassIsKnown()
    {
        var knowing = new ReadableValues();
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

    [Fact]
    public void Bytes_AreTheSame_ForRefusalsWithTheSameContent()
    {
        var values = new ReadableValues();

        Assert.Equal(
            values.Bytes(new Conflict("taken"), (_, _) => Guid.NewGuid()),
            values.Bytes(new Conflict("taken"), (_, _) => Guid.NewGuid())
        );
    }

    [Fact]
    public void Bytes_Differ_ForRefusalsWithAnotherContent()
    {
        var values = new ReadableValues();

        Assert.NotEqual(
            values.Bytes(new NoSuch<int>(7), (_, _) => Guid.NewGuid()),
            values.Bytes(new NoSuch<int>(8), (_, _) => Guid.NewGuid())
        );
    }

    [Fact]
    public void Bytes_Differ_ForRefusalsOfAnotherKind()
    {
        var values = new ReadableValues();

        Assert.NotEqual(
            values.Bytes(new NoSuch<int>(7), (_, _) => Guid.NewGuid()),
            values.Bytes(new Incomplete<int>(7), (_, _) => Guid.NewGuid())
        );
    }
}
