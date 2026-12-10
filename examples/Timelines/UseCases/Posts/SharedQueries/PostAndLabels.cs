namespace Timelines.UseCases.Posts.SharedQueries;

/// <summary>A post with the labels it carries.</summary>
public sealed record PostAndLabels(Post Post, IReadOnlyList<string> Labels);
