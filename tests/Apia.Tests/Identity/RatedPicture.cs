using System.Text.Json.Serialization;

namespace Apia.Tests.Identity;

/// <summary>Picture with a rating that JSON leaves out.</summary>
public sealed record RatedPicture(int Number, [property: JsonIgnore] int Rating) : Picture(Number);
