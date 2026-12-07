using Timelines.Entities;

namespace Timelines.Query;

/// <summary>A post with the labels it carries, the way a person reads it.</summary>
public sealed record ListedPost(Post Post, IReadOnlyList<string> Labels);
