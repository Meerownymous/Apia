namespace Apia.Tests.Identity;

/// <summary>Drawn picture.</summary>
// A query of an app may answer a record that inherits.
#pragma warning disable SNIP1028_Inheritance
public sealed record DrawnPicture(int Number) : Picture(Number);
#pragma warning restore SNIP1028_Inheritance
