namespace Apia.Tests.Entities;

/// <summary>Film reel whose minutes are a text instead of a number.</summary>
// An app may store a record that inherits from another one.
#pragma warning disable SNIP1028_Inheritance
public sealed record Reel(Guid MediumId, string Minutes) : Medium(MediumId);
#pragma warning restore SNIP1028_Inheritance
