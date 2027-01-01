using Apia.Memory.Blueprint;
using Apia.Test.Shared.Planting;
using Apia.Test.Shared.Theories;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Planting;

public sealed class PlantableEntityTests
{
    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Plant_SavesWhatBelongsToTheEntity(ITheoryMemory backend)
    {
        var memory = new JoinedBlueprint(
            new EntityBlueprint<User>(user => user.UserId),
            new EntityBlueprint<Post>(post => post.PostId)
        ).In(backend);
        var ada = new User(Guid.NewGuid(), "Ada");
        await new PlantableEntity<User>(
            ada,
            new BelongingPost("Hello"),
            new BelongingPost("Bye")
        ).Plant(memory);

        Assert.Equal(
            ["Bye", "Hello"],
            await memory.Entities<Post>()
                .Matching(post => post.AuthorId == ada.UserId)
                .Select(post => post.Content)
                .OrderBy(content => content)
                .ToListAsync()
        );
    }
}
