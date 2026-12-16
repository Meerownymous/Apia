namespace Apia_App.Posts;

/// <summary>The refusal of a wish about a post that nobody wrote.</summary>
public sealed record NoSuchPost(Guid PostId);
