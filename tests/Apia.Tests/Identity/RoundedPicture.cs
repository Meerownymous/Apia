using System.Text.Json.Serialization;

namespace Apia.Tests.Identity;

/// <summary>A picture whose width JSON shows in whole hundreds.</summary>
public sealed record RoundedPicture(
    int Number,
    [property: JsonConverter(typeof(WholeHundredsConverter))] int Width
) : Picture(Number);
