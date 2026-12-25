using Apia.Test.Shared.Seeding;
using SocialNetwork.Discussion.UseCases.Comments;
using SocialNetwork.Discussion.UseCases.Posts;

namespace SocialNetwork.Tests.Scenarios;

/// <summary>Comment on the post it belongs to.</summary>
public sealed class BelongingComment(string text, DateTime commentedAt)
    : BelongingEnvelope<Post>(post =>
        new Seed<Comment>(
            new Comment(Guid.NewGuid(), post.PostId, Guid.NewGuid(), text, commentedAt)
        )
    );
