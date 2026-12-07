namespace Timelines.UseCases.TaggingPost;

/// <summary>The pair a tag is identified by: one post carries one label once.</summary>
public sealed record PostAndLabel(Guid PostId, string Label);
