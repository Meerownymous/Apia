namespace Apia.Tests.Entities;

/// <summary>Medium with one still picture.</summary>
// An app may store a record that inherits.
#pragma warning disable STRICT1028
public sealed record Photo(Guid MediumId) : Medium(MediumId);
#pragma warning restore STRICT1028
