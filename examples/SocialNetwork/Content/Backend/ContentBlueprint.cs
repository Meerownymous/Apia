using Apia.Memory.Blueprint;
using SocialNetwork.Content.UseCases.Comments;
using SocialNetwork.Content.UseCases.Likes;
using SocialNetwork.Content.UseCases.Posts;

namespace SocialNetwork.Content.Backend;

/// <summary>The posts with their comments and likes.</summary>
public sealed class ContentBlueprint() : BlueprintEnvelope(
    new EntityBlueprint<Post>(new PostIdentity()),
    new EntityBlueprint<Comment>(new CommentIdentity()),
    new EntityBlueprint<Like>(new LikeIdentity())
);
