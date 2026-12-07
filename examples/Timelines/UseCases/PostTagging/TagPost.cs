namespace Timelines.UseCases.PostTagging;

/// <summary>A person's wish to label one of their posts.</summary>
public sealed record TagPost(Guid OwnerId, Guid PostId, string Label);
