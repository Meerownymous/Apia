namespace Timelines.UseCases.Videos;

/// <summary>Details of a video: its id, its owner, and the media type of its raw data.</summary>
public sealed record Video(Guid VideoId, Guid OwnerId, string MediaType);
