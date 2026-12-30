namespace Timelines.UseCases.Images;

/// <summary>Details of an image: its id, its owner, and the media type of its raw data.</summary>
public sealed record Image(Guid ImageId, Guid OwnerId, string MediaType);
