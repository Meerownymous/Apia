using System.Text.Json.Serialization;

namespace Apia.Tests.Identity;

/// <summary>A picture with a required grade that JSON leaves out.</summary>
public sealed record GradedPicture(int Number) : Picture(Number)
{
    [JsonIgnore] public required int Grade { get; init; }
}
