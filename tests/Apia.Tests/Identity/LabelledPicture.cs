namespace Apia.Tests.Identity;

/// <summary>Picture with a label.</summary>
// A query in an app may return a record that inherits from another one.
#pragma warning disable SNIP1028_Inheritance
public sealed record LabelledPicture(int Number, string Label) : Picture(Number);
#pragma warning restore SNIP1028_Inheritance
