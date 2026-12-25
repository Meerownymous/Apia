namespace Apia.Tests.Identity;

/// <summary>A picture whose length may be missing.</summary>
public sealed record MeasuredPicture(int Number, Length? Length) : Picture(Number);
