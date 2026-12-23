using System.Text.Json.Serialization;

namespace Apia.Tests.Identity;

/// <summary>A weight, which JSON shows in whole kilograms.</summary>
[JsonConverter(typeof(WholeKilogramsConverter))]
public sealed record Weight(int Grams);
