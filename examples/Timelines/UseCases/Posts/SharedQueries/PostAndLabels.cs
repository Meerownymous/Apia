namespace Timelines.UseCases.Posts.SharedQueries;

/// <summary>Post with its labels.</summary>
public sealed record PostAndLabels(Post Post, IReadOnlyList<string> Labels);
