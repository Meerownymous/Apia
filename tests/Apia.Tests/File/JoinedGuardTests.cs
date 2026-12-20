using Apia.File;
using Xunit;

namespace Apia.Tests.File;

public sealed class JoinedGuardTests
{
    [Fact]
    public async Task Run_TakesTheFirstTurnAheadOfTheSecond_AndThenWorks()
    {
        var order = new List<string>();
        await new JoinedGuard(
            new NotingGuard("first", order),
            new NotingGuard("second", order)
        ).Run(() =>
        {
            order.Add("work");
            return Task.FromResult(0);
        });
        Assert.Equal(["first", "second", "work"], order);
    }
}
