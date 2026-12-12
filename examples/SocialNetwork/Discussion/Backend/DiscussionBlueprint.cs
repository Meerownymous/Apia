using Apia.Indexes;
using Apia.Memory.Blueprint;
using SocialNetwork.Discussion.UseCases.Comments;
using SocialNetwork.Discussion.UseCases.Likes;
using SocialNetwork.Discussion.UseCases.Posts;

namespace SocialNetwork.Discussion.Backend;

/// <summary>A blueprint of posts by their authors, comments and likes by their posts.</summary>
public sealed class DiscussionBlueprint() : BlueprintEnvelope(
    new EntityBlueprint<Post>(
        post => post.PostId,
        new EntityIndexes<Post>(post => post.AuthorId)
    ),
    new EntityBlueprint<Comment>(
        comment => comment.CommentId,
        new EntityIndexes<Comment>(comment => comment.PostId)
    ),
    new EntityBlueprint<Like>(
        like => like.LikeId,
        new EntityIndexes<Like>(like => like.PostId)
    )
);
