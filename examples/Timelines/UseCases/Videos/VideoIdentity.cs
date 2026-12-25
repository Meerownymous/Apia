using Apia.Identity;

namespace Timelines.UseCases.Videos;

/// <summary>Identity of a video: its VideoId.</summary>
public sealed class VideoIdentity() : IdentityEnvelope<Video>(video => video.VideoId);
