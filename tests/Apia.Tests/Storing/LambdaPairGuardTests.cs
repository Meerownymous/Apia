using Xunit;

namespace Apia.Tests.Storing;

public sealed class LambdaPairGuardTests
{
    [Fact]
    public async Task Run_WorksBetweenTheTwoLambdas()
    {
        var order = new List<string>();
        await new TurnOrderGuard(order)
            .Run(() =>
            {
                order.Add("work");
                return Task.FromResult(0);
            });
        Assert.Equal(["taken", "work", "given back"], order);
    }

    [Fact]
    public async Task Run_GivesTheTurnBack_WhereTheWorkThrows()
    {
        var order = new List<string>();
        await Record.ExceptionAsync(() =>
            new TurnOrderGuard(order)
                .Run<int>(() => throw new InvalidOperationException())
        );
        Assert.Equal(["taken", "given back"], order);
    }
}
