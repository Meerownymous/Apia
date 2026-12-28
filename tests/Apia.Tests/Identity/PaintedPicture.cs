namespace Apia.Tests.Identity;

/// <summary>Painted picture.</summary>
// A query of an app may answer a record that inherits.
#pragma warning disable SNIP1028_Inheritance
public sealed record PaintedPicture(int Number) : Picture(Number);
#pragma warning restore SNIP1028_Inheritance
