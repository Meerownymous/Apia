using Apia.Identity;

namespace Timelines.UseCases.Videos;

/// <summary>The identity of a video: its own id.</summary>
public sealed class VideoIdentity() : IdentityEnvelope<Video>(video => video.VideoId);
