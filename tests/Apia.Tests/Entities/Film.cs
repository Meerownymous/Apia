namespace Apia.Tests.Entities;

/// <summary>Medium that runs for a number of minutes.</summary>
// An app may store a record that inherits from another one.
#pragma warning disable SNIP1028_Inheritance
public sealed record Film(Guid MediumId, int Minutes) : Medium(MediumId);
#pragma warning restore SNIP1028_Inheritance
