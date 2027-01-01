using Apia.Ram;
using Apia.Test.Shared;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;
using Xunit.Sdk;

namespace Apia.Tests;

public sealed class AssertMemoryTests
{
    [Fact]
    public async Task Commits_GivesTheResultOfTheWork() =>
        Assert.Equal(
            "done",
            await AssertMemory.Commits(() =>
                new RamMemory(new ExampleBlueprint())
                    .Commit(_ => Task.FromResult("done"))
            )
        );

    [Fact]
    public async Task Finds_NamesTheIdThatHoldsNothing()
    {
        var id = Guid.NewGuid();
        var posts = new RamMemory(new ExampleBlueprint())
            .Entities<Post>();

        Assert.Equal(
            $"There is no Post with the id {id}.",
            (await Assert.ThrowsAsync<FailException>(() => AssertMemory.Finds(() => posts.Entity(id)))).Message
        );
    }
}
