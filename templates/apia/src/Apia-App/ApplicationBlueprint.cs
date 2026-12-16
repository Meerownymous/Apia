using Apia.Memory.Blueprint;
using Apia_App.Likes;
using Apia_App.Posts;

namespace Apia_App;

/// <summary>The entities of this application, each with its id.</summary>
public sealed class ApplicationBlueprint() : BlueprintEnvelope(
    new EntityBlueprint<Post>(post => post.PostId),
    new EntityBlueprint<Like>(like => like.LikeId)
);
