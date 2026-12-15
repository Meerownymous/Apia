using Apia.Memory.Store;
using Xunit;

namespace Apia.Tests.Storing;

public sealed class LambdaGuardTests
{
    [Fact]
    public async Task Run_AnswersAsTheWorkDoes() =>
        Assert.Equal(
            7,
            await new LambdaGuard(work => work())
                .Run(() => Task.FromResult(7))
        );

    [Fact]
    public async Task Run_WorksInsideTheTurnOfTheLambda()
    {
        var order = new List<string>();
        await new LambdaGuard(async work =>
        {
            order.Add("taken");
            await work();
            order.Add("given back");
        }).Run(() =>
        {
            order.Add("work");
            return Task.FromResult(0);
        });
        Assert.Equal(["taken", "work", "given back"], order);
    }
}
