namespace Apia.Tests.Entities;

/// <summary>Medium that lasts some minutes.</summary>
// An app may store a record that inherits.
#pragma warning disable SNIP1028_Inheritance
public sealed record Film(Guid MediumId, int Minutes) : Medium(MediumId);
#pragma warning restore SNIP1028_Inheritance
