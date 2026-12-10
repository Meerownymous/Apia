namespace Timelines.UseCases.Photos;

/// <summary>The outcome of a request naming a post the person has no photo under.</summary>
public readonly record struct NoSuchPhoto(Guid PostId);
