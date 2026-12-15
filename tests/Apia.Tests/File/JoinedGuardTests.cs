using Apia.File;
using Apia.Memory.Store;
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

    /// <summary>A guard that notes its name into the given order as its turn begins.</summary>
    private sealed class NotingGuard(string name, List<string> order) : IGuard
    {
        public Task<TOutcome> Run<TOutcome>(Func<Task<TOutcome>> work)
        {
            order.Add(name);
            return work();
        }
    }
}
