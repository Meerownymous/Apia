using System.Text.Json.Serialization;

namespace Apia.Tests.Identity;

/// <summary>The numbers of some pictures and their ratings, which JSON leaves out.</summary>
public sealed record RatedPictures(IReadOnlyList<int> Numbers, [property: JsonIgnore] IReadOnlyList<int> Ratings);
