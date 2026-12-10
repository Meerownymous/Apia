using Apia.Test.Shared.Seeding;
using SocialNetwork.Content.UseCases.Comments;
using SocialNetwork.Content.UseCases.Posts;

namespace SocialNetwork.Tests.Scenarios;

/// <summary>A comment on a post, written at the given moment.</summary>
public sealed class BelongingComment(string text, DateTime commentedAt)
    : BelongingEnvelope<Post>(post =>
        new Seed<Comment>(
            new Comment(Guid.NewGuid(), post.PostId, Guid.NewGuid(), text, commentedAt)
        )
    );
