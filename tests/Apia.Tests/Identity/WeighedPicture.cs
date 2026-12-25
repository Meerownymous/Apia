namespace Apia.Tests.Identity;

/// <summary>Picture with its weight.</summary>
public sealed record WeighedPicture(int Number, Weight Weight) : Picture(Number);
