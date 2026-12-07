using Apia.Identity;
using Timelines.UseCases.Timelines.TimelineListing;
using Timelines.UseCases.Timelines.TimelinePosting;

namespace Timelines.UseCases.Posts.Data;

/// <summary>A post is stored under its own id.</summary>
public sealed class PostId() : IdentityEnvelope<Post>(entity => entity.PostId);
