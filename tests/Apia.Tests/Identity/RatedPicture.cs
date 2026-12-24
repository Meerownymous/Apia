using System.Text.Json.Serialization;

namespace Apia.Tests.Identity;

/// <summary>A picture whose rating JSON leaves out.</summary>
public sealed record RatedPicture(int Number, [property: JsonIgnore] int Rating) : Picture(Number);
