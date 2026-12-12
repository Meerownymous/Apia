namespace Timelines.UseCases.Posts;

/// <summary>One remembered thing in a timeline: its words, and the images and videos it shows.</summary>
public sealed record Post(
    Guid PostId,
    Guid TimelineId,
    Guid OwnerId,
    PostKind Kind,
    string Text,
    DateTime PostedAt,
    params PostContent[] Contents
);
