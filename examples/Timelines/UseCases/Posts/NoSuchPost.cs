namespace Timelines.UseCases.Posts;

/// <summary>The outcome that the person has no such post.</summary>
public readonly record struct NoSuchPost(Guid PostId);
