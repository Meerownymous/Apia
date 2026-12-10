namespace Timelines.UseCases.Photos;

/// <summary>The outcome that the person has no photo under the post.</summary>
public readonly record struct NoSuchPhoto(Guid PostId);
