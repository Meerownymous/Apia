using Apia;
using Apia.Query;
using Apia.Test.Shared.Backends;
using Eluvion.Refusal;
using Eluvion.UseCase;
using SocialNetwork.Discussion.UseCases.Posts;
using SocialNetwork.Eluvion.Discussion;
using SocialNetwork.Eluvion.Discussion.UseCases.Posts.Creation;
using SocialNetwork.Tests.Memory;
using Xunit;

namespace SocialNetwork.Tests.Eluvion.Discussion.UseCases.Posts;

public sealed class PostCreationTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_PostsTheTextOfTheMemberAtThisMoment(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var adaId = Guid.NewGuid();
        await memory.ScopedUseCase(
            wish => wish.AuthorId,
            discussion => new PostCreation(discussion.Memorizing(), () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc))
        ).Yield(new(adaId, "Hello", Audience.Followers));

        Assert.Equal(
            [(adaId, "Hello", Audience.Followers, new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc))],
            await memory.Entities<Post>()
                .All()
                .Select(post => (post.AuthorId, post.Text, post.Audience, post.PostedAt))
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_PostsATextTwice_WhenTheMemberWishesItTwice(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var creation = new PostCreation(memory.Memorizing(), () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc));
        var wish = new PostCreation.Wish(Guid.NewGuid(), "Hello", Audience.Everyone);
        await creation.Yield(wish);
        await creation.Yield(wish);

        Assert.Equal(
            2,
            await memory.Recall()
                .Projection(new CountQuery<Post>())
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_IsUnacceptable_WhenTheTextIsBlank(IFreshMemories memories)
    {
        Assert.Equal<object>(
            new Unacceptable("A post needs a text."),
            (
                await new PostCreation(
                    memories.Memory()
                        .Memorizing(),
                    () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc)
                ).Yield(new(Guid.NewGuid(), " ", Audience.Everyone))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_LeavesNoPost_WhenTheTextIsBlank(IFreshMemories memories)
    {
        var memory = memories.Memory();
        await new PostCreation(memory.Memorizing(), () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc))
            .Yield(new(Guid.NewGuid(), " ", Audience.Everyone));

        Assert.Empty(
            await memory.Entities<Post>()
                .All()
                .ToListAsync()
        );
    }
}
