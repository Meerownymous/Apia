namespace Apia.Tests.Identity;

/// <summary>Painted picture.</summary>
// A query of an app may answer a record that inherits.
#pragma warning disable STRICT1028
public sealed record PaintedPicture(int Number) : Picture(Number);
#pragma warning restore STRICT1028
