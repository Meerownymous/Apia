using Apia.Composition;
using Apia.Identity;
using Apia.Memory;
using Apia.Test.Shared.Seeding;
using Apia.Test.Shared.Theories;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Seeding;

public sealed class SeedTests
{
    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Plant_SavesWhatBelongsToTheEntity(ITheoryMemory backend)
    {
        var memory = new JoinedBlueprint(
            new EntityBlueprint<User>(user => user.UserId),
            new EntityBlueprint<Post>(post => post.PostId)
        )
            .In(backend);
        var ada = new User(Guid.NewGuid(), "Ada");
        await new Seed<User>(
            ada,
            new BelongingPost("Hello"),
            new BelongingPost("Bye")
        )
            .Plant(memory);

        Assert.Equal(
            ["Bye", "Hello"],
            await memory.Matching<Post>(post => post.AuthorId == ada.UserId)
                .Select(post => post.Content)
                .OrderBy(content => content)
                .ToListAsync()
        );
    }
}
