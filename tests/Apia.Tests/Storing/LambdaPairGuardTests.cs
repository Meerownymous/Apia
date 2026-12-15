using Apia.Memory.Store;
using Xunit;

namespace Apia.Tests.Storing;

public sealed class LambdaPairGuardTests
{
    [Fact]
    public async Task Run_WorksBetweenTheTwoLambdas()
    {
        var order = new List<string>();
        await GuardNotingInto(order)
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
            GuardNotingInto(order)
                .Run<int>(() => throw new InvalidOperationException())
        );
        Assert.Equal(["taken", "given back"], order);
    }

    /// <summary>A guard that notes into the given order when its turn is taken and given back.</summary>
    private static LambdaPairGuard GuardNotingInto(List<string> order) =>
        new(
            () =>
            {
                order.Add("taken");
                return Task.CompletedTask;
            },
            () => order.Add("given back")
        );
}
