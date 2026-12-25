namespace Timelines.UseCases.Posts;

/// <summary>Entry in a timeline: a text, and the images and videos it shows.</summary>
public sealed record Post(
    Guid PostId,
    Guid TimelineId,
    Guid OwnerId,
    PostKind Kind,
    string Text,
    DateTime PostedAt,
    params PostContent[] Contents
);
