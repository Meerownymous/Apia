using Apia.Ram;
using Apia.Test.Shared;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;
using Xunit.Sdk;

namespace Apia.Tests;

public sealed class AssertRecallTests
{
    [Fact]
    public async Task Finds_NamesTheIdThatHoldsNothing()
    {
        var id = Guid.NewGuid();
        var posts = new RamMemory(new ExampleBlueprint())
            .Recall()
            .Entities<Post>();

        Assert.Equal(
            $"There is no Post with the id {id}.",
            (await Assert.ThrowsAsync<FailException>(() => AssertRecall.Finds(() => posts.Entity(id)))).Message
        );
    }
}
