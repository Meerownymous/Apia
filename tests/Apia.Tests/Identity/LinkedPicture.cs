using System.Text.Json.Serialization;

namespace Apia.Tests.Identity;

/// <summary>A picture and those it links to, which JSON leaves out.</summary>
public sealed record LinkedPicture(int Number, [property: JsonIgnore] IReadOnlyList<Picture> Links) : Picture(Number);
