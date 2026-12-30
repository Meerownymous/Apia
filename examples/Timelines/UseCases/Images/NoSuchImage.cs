namespace Timelines.UseCases.Images;

/// <summary>Outcome: the person has no image in this post.</summary>
public readonly record struct NoSuchImage(Guid PostId);
