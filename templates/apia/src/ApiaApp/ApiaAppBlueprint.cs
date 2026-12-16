using Apia.Memory.Blueprint;
using ApiaApp.Likes;
using ApiaApp.Posts;

namespace ApiaApp;

/// <summary>The entities of this application, each with its id.</summary>
public sealed class ApiaAppBlueprint() : BlueprintEnvelope(
    new EntityBlueprint<Post>(post => post.PostId),
    new EntityBlueprint<Like>(like => like.LikeId)
);
