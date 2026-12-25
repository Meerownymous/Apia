namespace Apia.Tests.Identity;

/// <summary>Picture whose length may be missing.</summary>
public sealed record MeasuredPicture(int Number, Length? Length) : Picture(Number);
