using Apia.Memory.Blueprint;
using SocialNetwork.Discussion.UseCases.Comments;
using SocialNetwork.Discussion.UseCases.Likes;
using SocialNetwork.Discussion.UseCases.Posts;

namespace SocialNetwork.Discussion.Backend;

/// <summary>A blueprint of posts, comments and likes.</summary>
public sealed class DiscussionBlueprint() : BlueprintEnvelope(
    new EntityBlueprint<Post>(post => post.PostId),
    new EntityBlueprint<Comment>(comment => comment.CommentId),
    new EntityBlueprint<Like>(like => like.LikeId)
);
