using Apia.Kinds;
using Xunit;

namespace Apia.Tests.Kinds;

/// <summary>The own kind, which hands its own value over as the kind asked where the two are the same.</summary>
public sealed class ComparedOwnKindTests
{
    [Fact]
    public void IsOwn_Holds_ForTheOwnKind() =>
        Assert.True(
            new ComparedOwnKind<string>()
                .IsOwn<string>()
        );

    [Fact]
    public void IsOwn_Fails_ForAnotherKind() =>
        Assert.False(
            new ComparedOwnKind<string>()
                .IsOwn<Uri>()
        );

    [Fact]
    public void IsOwn_Fails_ForAKindTheOwnOneConvertsTo() =>
        Assert.False(
            new ComparedOwnKind<IEnumerable<string>>()
                .IsOwn<IEnumerable<object>>()
        );

    [Fact]
    public void Own_AnswersTheOwnValue_ForTheOwnKind() =>
        Assert.Equal(
            "own",
            new ComparedOwnKind<string>()
                .Own<string>("own")
        );

    [Fact]
    public void Own_Throws_ForAnotherKind() =>
        Assert.Throws<InvalidOperationException>(() =>
            new ComparedOwnKind<string>()
                .Own<Uri>("own")
        );

    [Fact]
    public void Own_TakesNoBytes_ForTheOwnKind()
    {
        // Asked once before, so that what the first ask loads is not counted.
        new ComparedOwnKind<string>()
            .Own<string>("own");
        var before = GC.GetAllocatedBytesForCurrentThread();
        new ComparedOwnKind<string>()
            .Own<string>("own");

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }
}
