namespace Timelines.UseCases.Tags;

/// <summary>Label on a post, with the owner of the post.</summary>
public sealed record Tag(Guid TagId, Guid PostId, Guid OwnerId, string Label);
