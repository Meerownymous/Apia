namespace Timelines.UseCases.Posts.SharedQueries;

/// <summary>A post with the labels it carries, the way a person reads it.</summary>
public sealed record PostAndLabels(Post Post, IReadOnlyList<string> Labels);
