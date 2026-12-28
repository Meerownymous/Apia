namespace Apia.Tests.Identity;

/// <summary>Drawn picture.</summary>
// A query of an app may answer a record that inherits.
#pragma warning disable STRICT1028
public sealed record DrawnPicture(int Number) : Picture(Number);
#pragma warning restore STRICT1028
