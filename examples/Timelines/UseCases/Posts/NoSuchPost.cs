namespace Timelines.UseCases.Posts;

/// <summary>Outcome: the person has no such post.</summary>
public readonly record struct NoSuchPost(Guid PostId);
