using Apia;
using Apia.Test.Shared.Backends;
using SocialNetwork.Discussion;
using SocialNetwork.Discussion.UseCases.Posts;
using SocialNetwork.Discussion.UseCases.Posts.Creation;
using SocialNetwork.Tests.Memory;
using Xunit;

namespace SocialNetwork.Tests.Discussion.UseCases.Posts;

public sealed class PostCreationTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_PostsTheTextOfTheMemberAtThisMoment(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var noon = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var adaId = Guid.NewGuid();
        await memory.ScopedUseCase(
            wish => wish.AuthorId,
            discussion => new PostCreation(discussion.Memorizing(), () => noon)
        ).Run(new(adaId, "Hello", Audience.Everyone));

        Assert.Equal(
            [(adaId, "Hello", noon)],
            await memory.Entities<Post>()
                .All()
                .Select(post => (post.AuthorId, post.Text, post.PostedAt))
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersTheIdOfThePost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = await memory.ScopedUseCase(
            wish => wish.AuthorId,
            discussion => new PostCreation(
                discussion.Memorizing(),
                () => new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc)
            )
        ).Run(new(Guid.NewGuid(), "Hello", Audience.Everyone))
            .Match(created => created.PostId, _ => Guid.Empty, _ => Guid.Empty);

        Assert.Equal(
            [postId],
            await memory.Entities<Post>()
                .All()
                .Select(post => post.PostId)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsThePostForTheFollowers_WhenTheMemberWishesIt(IFreshMemories memories)
    {
        var memory = memories.Memory();
        await memory.ScopedUseCase(
            wish => wish.AuthorId,
            discussion => new PostCreation(
                discussion.Memorizing(),
                () => new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc)
            )
        ).Run(new(Guid.NewGuid(), "Among us", Audience.Followers));

        Assert.Equal(
            [Audience.Followers],
            await memory.Entities<Post>()
                .All()
                .Select(post => post.Audience)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_PostsOneTextTwice_WhenTheMemberWishesItTwice(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var creation = memory.ScopedUseCase(
            wish => wish.AuthorId,
            discussion => new PostCreation(
                discussion.Memorizing(),
                () => new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc)
            )
        );
        var wish = new PostCreation.Wish(Guid.NewGuid(), "Good morning", Audience.Everyone);
        await creation.Run(wish);
        await creation.Run(wish);

        Assert.Equal(
            2,
            await memory.Entities<Post>()
                .All()
                .CountAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsUnacceptable_WhenTheTextIsBlank(IFreshMemories memories) =>
        Assert.True(
            await memories.Memory()
                .ScopedUseCase(
                    wish => wish.AuthorId,
                    discussion => new PostCreation(
                        discussion.Memorizing(),
                        () => new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc)
                    )
                ).Run(new(Guid.NewGuid(), " ", Audience.Everyone))
                .Match(_ => false, unacceptable => true, _ => false)
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesNoPost_WhenTheTextIsBlank(IFreshMemories memories)
    {
        var memory = memories.Memory();
        await memory.ScopedUseCase(
            wish => wish.AuthorId,
            discussion => new PostCreation(
                discussion.Memorizing(),
                () => new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc)
            )
        ).Run(new(Guid.NewGuid(), " ", Audience.Everyone));

        Assert.Empty(
            await memory.Entities<Post>()
                .All()
                .ToListAsync()
        );
    }
}
