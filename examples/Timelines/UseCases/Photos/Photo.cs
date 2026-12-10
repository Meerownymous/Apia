namespace Timelines.UseCases.Photos;

/// <summary>What a timeline keeps about the picture of a photo post: the post, and the media type its raw data is in.</summary>
public sealed record Photo(Guid PostId, string MediaType);
