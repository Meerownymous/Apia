namespace Timelines.UseCases.Photos;

/// <summary>The details of a picture: the post it belongs to, its owner, and the media type of its raw data.</summary>
public sealed record Photo(Guid PostId, Guid OwnerId, string MediaType);
