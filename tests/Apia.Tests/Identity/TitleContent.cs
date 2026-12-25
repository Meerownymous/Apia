namespace Apia.Tests.Identity;

/// <summary>A title as the content of an HTTP request.</summary>
// It stands for a result of an app that inherits from a class of the SDK.
#pragma warning disable STRICT1003
public sealed class TitleContent(string title) : StringContent(title);
#pragma warning restore STRICT1003
