namespace Timelines.UseCases.Posts;

/// <summary>The outcome of a request naming a post the person does not have.</summary>
public readonly record struct NoSuchPost(Guid PostId);
