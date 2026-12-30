namespace Timelines.UseCases.Videos;

/// <summary>Outcome: the person has no video in this post.</summary>
public readonly record struct NoSuchVideo(Guid PostId);
