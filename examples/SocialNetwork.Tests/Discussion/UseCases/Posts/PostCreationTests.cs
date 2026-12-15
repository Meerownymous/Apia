using Apia;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Test.Shared.Backends;
using SocialNetwork.Discussion;
using SocialNetwork.Discussion.UseCases.Posts;
using SocialNetwork.Discussion.UseCases.Posts.Creation;
using SocialNetwork.Tests.Backend;
using Xunit;

namespace SocialNetwork.Tests.Discussion.UseCases.Posts;

public sealed class PostCreationTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_PostsTheTextOfTheMemberAtThisMoment(IFreshMemories memories)
    {
        var discussion = new ScopedMemory(memories.Memory(), new EmptyWarps(), new DiscussionScopes());
        var noon = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var adaId = Guid.NewGuid();
        await new PostCreation(discussion.Memorizing(), () => noon)
            .Run(new(adaId, "Hello"));

        Assert.Equal(
            [(adaId, "Hello", noon)],
            await discussion.Entities<Post>()
                .All()
                .Select(post => (post.AuthorId, post.Text, post.PostedAt))
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_PostsOneTextTwice_WhenTheMemberWishesItTwice(IFreshMemories memories)
    {
        var discussion = new ScopedMemory(memories.Memory(), new EmptyWarps(), new DiscussionScopes());
        var creation = new PostCreation(discussion.Memorizing(), () => new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc));
        var wish = new PostCreation.Wish(Guid.NewGuid(), "Good morning");
        await creation.Run(wish);
        await creation.Run(wish);

        Assert.Equal(
            2,
            await discussion.Entities<Post>()
                .All()
                .CountAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsUnacceptable_WhenTheTextIsBlank(IFreshMemories memories) =>
        Assert.True(
            await new PostCreation(
                new ScopedMemory(memories.Memory(), new EmptyWarps(), new DiscussionScopes())
                    .Memorizing(),
                () => new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc)
            ).Run(new(Guid.NewGuid(), " "))
                .Match(_ => false, unacceptable => true, _ => false)
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesNoPost_WhenTheTextIsBlank(IFreshMemories memories)
    {
        var discussion = new ScopedMemory(memories.Memory(), new EmptyWarps(), new DiscussionScopes());
        await new PostCreation(discussion.Memorizing(), () => new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc))
            .Run(new(Guid.NewGuid(), " "));

        Assert.Empty(
            await discussion.Entities<Post>()
                .All()
                .ToListAsync()
        );
    }
}
