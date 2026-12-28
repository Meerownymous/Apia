namespace Apia.Tests.Entities;

/// <summary>Medium with moving pictures.</summary>
// An app may store a record that inherits.
#pragma warning disable STRICT1028
public sealed record Clip(Guid MediumId) : Medium(MediumId);
#pragma warning restore STRICT1028
