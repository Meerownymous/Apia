namespace Timelines.UseCases.Images;

/// <summary>Details of an image: id, owner, and media type of its raw data.</summary>
public sealed record Image(Guid ImageId, Guid OwnerId, string MediaType);
