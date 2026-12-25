using System.Text.Json.Serialization;

namespace Apia.Tests.Identity;

/// <summary>A picture with links to other pictures, which JSON leaves out.</summary>
public sealed record LinkedPicture(int Number, [property: JsonIgnore] IReadOnlyList<Picture> Links) : Picture(Number);
