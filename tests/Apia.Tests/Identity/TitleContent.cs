namespace Apia.Tests.Identity;

/// <summary>Title as the content of an HTTP request.</summary>
// Stands for a result of an app that inherits from an SDK class.
#pragma warning disable STRICT1003
public sealed class TitleContent(string title) : StringContent(title);
#pragma warning restore STRICT1003
