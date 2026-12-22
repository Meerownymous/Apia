using Apia.Memory.Branch.Commit;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Apia.Tests.Scoping;
using Apia.Tests.Seeding;
using Xunit;

namespace Apia.Tests;

public sealed class StaleAnswersTests
{
    [Fact]
    public async Task Answers_NameTheAggregateAnsweredDifferently()
    {
        var memory = new RamMemory(new ExampleBlueprint());

        Assert.Contains(
            new ChangedAnswer($"{new AllPostsQuery()}"),
            await new OutrunReading(memory)
                .Plant(
                    memory.Scoped(
                        new UsernameScopes("Ada")
                    )
                ).Match(_ => throw new InvalidOperationException("Committed"), stale => stale.Answers)
        );
    }

    [Fact]
    public async Task Answers_LeaveOutTheAggregateAnsweredTheSame()
    {
        var memory = new RamMemory(new ExampleBlueprint());

        Assert.DoesNotContain(
            new ChangedAnswer($"{new AllEntitiesQuery<User>()}"),
            await new OutrunReading(memory)
                .Plant(
                    memory.Scoped(
                        new UsernameScopes("Ada")
                    )
                ).Match(_ => throw new InvalidOperationException("Committed"), stale => stale.Answers)
        );
    }
}
