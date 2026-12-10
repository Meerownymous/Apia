namespace Timelines.UseCases.Videos;

/// <summary>The details of a video: its own id, its owner, and the media type of its raw data.</summary>
public sealed record Video(Guid VideoId, Guid OwnerId, string MediaType);
