namespace Timelines.UseCases.Posts.SharedQueries;

/// <summary>A post with its labels.</summary>
public sealed record PostAndLabels(Post Post, IReadOnlyList<string> Labels);
