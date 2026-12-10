using Apia.Memory.Blueprint;
using SocialNetwork.Discussion.UseCases.Comments;
using SocialNetwork.Discussion.UseCases.Likes;
using SocialNetwork.Discussion.UseCases.Posts;

namespace SocialNetwork.Discussion.Backend;

/// <summary>A blueprint of posts, comments and likes.</summary>
public sealed class DiscussionBlueprint() : BlueprintEnvelope(
    new EntityBlueprint<Post>(new PostIdentity()),
    new EntityBlueprint<Comment>(new CommentIdentity()),
    new EntityBlueprint<Like>(new LikeIdentity())
);
