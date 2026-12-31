using Xunit;

namespace Apia.Tests;

public sealed class ExceptionChainTests
{
    [Fact]
    public void GivesTheExceptionAndEachOneItWraps() =>
        Assert.Equal(
            ["outer", "middle", "inner"],
            new ExceptionChain(
                new InvalidOperationException(
                    "outer",
                    new TimeoutException(
                        "middle",
                        new ArgumentException("inner")
                    )
                )
            ).Select(exception => exception.Message)
        );
}
