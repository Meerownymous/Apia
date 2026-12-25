using System.Text.Json.Serialization;

namespace Apia.Tests.Identity;

/// <summary>The numbers of some pictures, with ratings that JSON leaves out.</summary>
public sealed record RatedPictures(IReadOnlyList<int> Numbers, [property: JsonIgnore] IReadOnlyList<int> Ratings);
