namespace Timelines.UseCases.Images;

/// <summary>The details of an image: its own id, its owner, and the media type of its raw data.</summary>
public sealed record Image(Guid ImageId, Guid OwnerId, string MediaType);
