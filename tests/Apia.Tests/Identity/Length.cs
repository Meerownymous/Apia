using System.Text.Json.Serialization;

namespace Apia.Tests.Identity;

/// <summary>Length, which JSON shows in whole metres.</summary>
[JsonConverter(typeof(WholeMetresConverter))]
public readonly record struct Length(int Centimetres);
