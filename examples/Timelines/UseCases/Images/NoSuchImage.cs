namespace Timelines.UseCases.Images;

/// <summary>The outcome that the person has no image under the post.</summary>
public readonly record struct NoSuchImage(Guid PostId);
