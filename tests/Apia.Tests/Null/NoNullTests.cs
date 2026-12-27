using Apia.Null;
using Xunit;

namespace Apia.Tests.Null;

public sealed class NoNullTests
{
    [Fact]
    public void Value_IsTheGivenValue() =>
        Assert.Equal(
            "hello",
            new NoNull<string>("hello", () => new InvalidOperationException())
                .Value()
        );

    [Fact]
    public void Value_Throws_ForNull() =>
        Assert.Throws<InvalidOperationException>(() =>
            new NoNull<string>(
                Environment.GetEnvironmentVariable($"MISSING_{Guid.NewGuid():N}"),
                () => new InvalidOperationException()
            ).Value()
        );
}
