using Xunit;

namespace Apia.Tests.Storing;

public sealed class VolatileValueTests
{
    [Fact]
    public void Value_IsTheFirstOne_UntilAnotherReplacesIt() =>
        Assert.Equal(
            "first",
            new VolatileValue<string>("first")
                .Value()
        );

    [Fact]
    public void Value_IsTheOneThatReplacedItLast()
    {
        var text = new VolatileValue<string>("first");
        text.Replace("second");
        text.Replace("third");

        Assert.Equal("third", text.Value());
    }
}
