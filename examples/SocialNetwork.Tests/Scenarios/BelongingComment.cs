using Apia.Test.Shared.Seeding;
using SocialNetwork.Discussion.UseCases.Comments;
using SocialNetwork.Discussion.UseCases.Posts;

namespace SocialNetwork.Tests.Scenarios;

/// <summary>A comment on the post that it belongs to, written at the given time.</summary>
public sealed class BelongingComment(string text, DateTime commentedAt)
    : BelongingEnvelope<Post>(post =>
        new Seed<Comment>(
            new Comment(Guid.NewGuid(), post.PostId, Guid.NewGuid(), text, commentedAt)
        )
    );
