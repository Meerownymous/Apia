namespace Timelines.UseCases.Videos;

/// <summary>The outcome that the person has no video under the post.</summary>
public readonly record struct NoSuchVideo(Guid PostId);
