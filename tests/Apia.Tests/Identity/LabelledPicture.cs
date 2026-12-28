namespace Apia.Tests.Identity;

/// <summary>Picture with a label.</summary>
// A query of an app may answer a record that inherits.
#pragma warning disable STRICT1028
public sealed record LabelledPicture(int Number, string Label) : Picture(Number);
#pragma warning restore STRICT1028
