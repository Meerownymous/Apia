namespace Apia.Tests.Identity;

/// <summary>Picture with a label.</summary>
// A query of an app may answer a record that inherits.
#pragma warning disable SNIP1028_Inheritance
public sealed record LabelledPicture(int Number, string Label) : Picture(Number);
#pragma warning restore SNIP1028_Inheritance
