namespace Apia.Tests.Identity;

/// <summary>A picture with its weight.</summary>
public sealed record WeighedPicture(int Number, Weight Weight) : Picture(Number);
