namespace Timelines.UseCases.Posts;

/// <summary>One remembered thing in a timeline, showing the blob its blob id names, or none with a blob id of all zeroes.</summary>
public sealed record Post(
    Guid PostId,
    Guid TimelineId,
    Guid OwnerId,
    PostKind Kind,
    string Content,
    Guid BlobId,
    DateTime PostedAt
);
