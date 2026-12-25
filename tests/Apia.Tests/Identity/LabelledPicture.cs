namespace Apia.Tests.Identity;

/// <summary>Picture with a label.</summary>
public sealed record LabelledPicture(int Number, string Label) : Picture(Number);
