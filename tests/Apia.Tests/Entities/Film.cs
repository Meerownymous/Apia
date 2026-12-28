namespace Apia.Tests.Entities;

/// <summary>Medium that lasts some minutes.</summary>
// An app may store a record that inherits.
#pragma warning disable STRICT1028
public sealed record Film(Guid MediumId, int Minutes) : Medium(MediumId);
#pragma warning restore STRICT1028
