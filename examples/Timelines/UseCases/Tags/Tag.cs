namespace Timelines.UseCases.Tags;

/// <summary>A label on one post, with the owner of the post.</summary>
public sealed record Tag(Guid TagId, Guid PostId, Guid OwnerId, string Label);
