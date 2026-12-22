namespace Apia.Tests.Identity;

/// <summary>A picture with a label.</summary>
public sealed record LabelledPicture(int Number, string Label) : Picture(Number);
