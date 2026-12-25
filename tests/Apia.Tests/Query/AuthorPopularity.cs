using System.Text.Json.Serialization;

namespace Apia.Tests.Query;

/// <summary>An author and the likes of their posts.</summary>
// JSON leaves out the likes.
public sealed record AuthorPopularity(Guid AuthorId, [property: JsonIgnore] int LikeCount);
