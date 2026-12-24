namespace Apia.Tests.Identity;

/// <summary>A picture whose length somebody may have measured.</summary>
public sealed record MeasuredPicture(int Number, Length? Length) : Picture(Number);
