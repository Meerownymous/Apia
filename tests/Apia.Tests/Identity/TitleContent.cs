namespace Apia.Tests.Identity;

/// <summary>A title as the content of a request.</summary>
// It stands for a result an app derives from a class of the SDK.
#pragma warning disable STRICT1003
public sealed class TitleContent(string title) : StringContent(title);
#pragma warning restore STRICT1003
