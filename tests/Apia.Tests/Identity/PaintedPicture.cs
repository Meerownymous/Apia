namespace Apia.Tests.Identity;

/// <summary>Painted picture.</summary>
// A query in an app may return a record that inherits from another one.
#pragma warning disable SNIP1028_Inheritance
public sealed record PaintedPicture(int Number) : Picture(Number);
#pragma warning restore SNIP1028_Inheritance
