using Apia.Composition;
using Apia.Identity;
using Apia.Memory;
using Apia.Test.Shared.Seeding;
using Apia.Test.Shared.Theories;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Seeding;

/// <summary>A scenario planted into a memory of every backend.</summary>
public sealed class ScenarioTests
{
    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Plant_SavesTheSeedsOfEveryNestedScenario(ITheoryMemory backend)
    {
        var memory = new Blueprint(
            new IdentityFor<User>(user => user.UserId)
        )
            .In(backend);
        await new Scenario(
            new Scenario(
                new Seed<User>(
                    new User(Guid.NewGuid(), "Ada")
                )
            ),
            new Seed<User>(
                new User(Guid.NewGuid(), "Bob")
            )
        )
            .Plant(memory);

        Assert.Equal(
            new[] { "Ada", "Bob" },
            (
                await memory.All<User>()
                    .ToListAsync()
            )
                .Select(user => user.Username)
                .Order()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Plant_SavesTheLaterEntity_OfTwoUnderOneId(ITheoryMemory backend)
    {
        var memory = new Blueprint(
            new IdentityFor<User>(user => user.UserId)
        )
            .In(backend);
        var ada = new User(Guid.NewGuid(), "Ada");
        await new Scenario(
            new Seed<User>(ada),
            new Seed<User>(ada with { Username = "Grace" })
        )
            .Plant(memory);

        Assert.Equal(
            "Grace",
            await memory.Entity<User>(ada.UserId)
                .Match(found => found.Username, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Plant_WritesNothing_WhenOneSeedCannotBeSaved(ITheoryMemory backend)
    {
        var memory = new Blueprint(
            new IdentityFor<User>(user => user.UserId)
        )
            .In(backend);
        var ada = new User(Guid.NewGuid(), "Ada");
        await Record.ExceptionAsync(
            () =>
                new Scenario(
                    new Seed<User>(ada),
                    new Seed<Note>(
                        new Note(Guid.NewGuid(), "unidentified")
                    )
                )
                    .Plant(memory)
        );

        Assert.True(
            await memory.Entity<User>(ada.UserId)
                .Match(_ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Plant_AnswersCommitted(ITheoryMemory backend) =>
        Assert.True(
            await new Scenario(
                new Seed<User>(
                    new User(Guid.NewGuid(), "Ada")
                )
            )
                .Plant(
                    new Blueprint(
                        new IdentityFor<User>(user => user.UserId)
                    )
                        .In(backend)
                )
                .Match(_ => true, _ => false)
        );

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Plant_AnswersStale_WhenAReadMadeWhileStagingWasOvertaken(ITheoryMemory backend)
    {
        var memory = new Blueprint(
            new IdentityFor<User>(user => user.UserId)
        )
            .In(backend);

        Assert.True(
            await new OvertakenSeed(
                memory,
                new User(Guid.NewGuid(), "Ada")
            )
                .Plant(memory)
                .Match(_ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Plant_WritesNothing_WhenItAnswersStale(ITheoryMemory backend)
    {
        var memory = new Blueprint(
            new IdentityFor<User>(user => user.UserId)
        )
            .In(backend);
        var ada = new User(Guid.NewGuid(), "Ada");
        await new OvertakenSeed(memory, ada)
            .Plant(memory);

        Assert.Equal(
            "Ada",
            await memory.Entity<User>(ada.UserId)
                .Match(found => found.Username, _ => throw new InvalidOperationException("NotFound"))
        );
    }
}
