using Apia.Composition;
using Apia.Identity;
using Apia.Memory;
using Apia.Seeding;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Seeding;

public sealed class SeedTests
{
    [SkippableTheory]
    [ClassData(typeof(Storages))]
    public async Task Plant_SavesWhatBelongsToTheEntity(IStorage storage)
    {
        var memory = new Blueprint(
            new IdentityFor<User>(user => user.UserId),
            new IdentityFor<Post>(post => post.PostId)
        )
            .In(storage);
        var ada = new User(Guid.NewGuid(), "Ada");
        await new Seed<User>(
            ada,
            new PostOfUser("Hello"),
            new PostOfUser("Bye")
        )
            .Plant(memory);

        Assert.Equal(
            ["Bye", "Hello"],
            await memory.Recall()
                .Vault<Post>()
                .Matching(post => post.AuthorId == ada.UserId)
                .Select(post => post.Content)
                .OrderBy(content => content)
                .ToListAsync()
        );
    }
}
