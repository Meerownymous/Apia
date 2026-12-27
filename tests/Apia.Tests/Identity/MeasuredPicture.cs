namespace Apia.Tests.Identity;

/// <summary>Picture whose length may be missing.</summary>
// An app may store an entity with a ?, and this one holds Apia to it.
#pragma warning disable STRICT1026
public sealed record MeasuredPicture(int Number, Length? Length) : Picture(Number);
#pragma warning restore STRICT1026
