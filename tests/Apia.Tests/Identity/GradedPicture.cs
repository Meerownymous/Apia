using System.Text.Json.Serialization;

namespace Apia.Tests.Identity;

/// <summary>A picture that needs a grade, which JSON leaves out.</summary>
public sealed record GradedPicture(int Number) : Picture(Number)
{
    [JsonIgnore] public required int Grade { get; init; }
}
