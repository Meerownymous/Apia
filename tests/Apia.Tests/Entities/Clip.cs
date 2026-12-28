namespace Apia.Tests.Entities;

/// <summary>Medium with moving pictures.</summary>
// An app may store a record that inherits.
#pragma warning disable SNIP1028_Inheritance
public sealed record Clip(Guid MediumId) : Medium(MediumId);
#pragma warning restore SNIP1028_Inheritance
