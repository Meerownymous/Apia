namespace Apia_App.Posts;

/// <summary>Text by an author.</summary>
public sealed record Post(Guid PostId, Guid AuthorId, string Content);
