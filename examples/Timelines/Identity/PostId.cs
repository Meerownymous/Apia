using Apia.Identity;
using Timelines.Entities;

namespace Timelines.Identity;

/// <summary>A post is stored under its own id.</summary>
public sealed class PostId : IIdentity<Post>
{
    public Guid Of(Post entity) => entity.PostId;
}
