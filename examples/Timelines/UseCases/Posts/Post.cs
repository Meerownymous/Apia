namespace Timelines.UseCases.Posts;

/// <summary>One entry in a timeline: a text, and the images and videos that it shows.</summary>
public sealed record Post(
    Guid PostId,
    Guid TimelineId,
    Guid OwnerId,
    PostKind Kind,
    string Text,
    DateTime PostedAt,
    params PostContent[] Contents
);
