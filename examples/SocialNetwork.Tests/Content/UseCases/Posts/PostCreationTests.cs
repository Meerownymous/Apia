using Apia;
using SocialNetwork.Content.UseCases.Posts;
using SocialNetwork.Content.UseCases.Posts.Creation;
using SocialNetwork.Tests.Backend;
using Xunit;

namespace SocialNetwork.Tests.Content.UseCases.Posts;

public sealed class PostCreationTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_PostsTheTextOfTheMemberAtThisMoment(IFreshMemories memories)
    {
        var content = memories.Content();
        var noon = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var adaId = Guid.NewGuid();
        await new PostCreation(content.Branches(), () => noon)
            .Run(new(adaId, "Hello"));

        Assert.Equal(
            [(adaId, "Hello", noon)],
            await content.All<Post>()
                .Select(post => (post.AuthorId, post.Text, post.PostedAt))
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_PostsOneTextTwice_WhenTheMemberWishesItTwice(IFreshMemories memories)
    {
        var content = memories.Content();
        var noon = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var creation = new PostCreation(content.Branches(), () => noon);
        var wish = new PostCreation.Wish(Guid.NewGuid(), "Good morning");
        await creation.Run(wish);
        await creation.Run(wish);

        Assert.Equal(
            2,
            await content.All<Post>()
                .CountAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsUnacceptable_WhenTheTextIsBlank(IFreshMemories memories) =>
        Assert.True(
            await new PostCreation(
                memories.Content()
                    .Branches(),
                () => new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc)
            )
                .Run(new(Guid.NewGuid(), " "))
                .Match(_ => false, _ => true, _ => false)
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesNoPost_WhenTheTextIsBlank(IFreshMemories memories)
    {
        var content = memories.Content();
        var noon = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        await new PostCreation(content.Branches(), () => noon)
            .Run(new(Guid.NewGuid(), " "));

        Assert.Empty(
            await content.All<Post>()
                .ToListAsync()
        );
    }
}
