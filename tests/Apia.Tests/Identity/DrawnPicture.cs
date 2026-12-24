namespace Apia.Tests.Identity;

/// <summary>A picture that somebody drew.</summary>
public sealed record DrawnPicture(int Number) : Picture(Number);
