namespace Apia.Tests.Entities;

/// <summary>Film reel whose minutes are a text, not a number.</summary>
// An app may store a record that inherits.
#pragma warning disable STRICT1028
public sealed record Reel(Guid MediumId, string Minutes) : Medium(MediumId);
#pragma warning restore STRICT1028
