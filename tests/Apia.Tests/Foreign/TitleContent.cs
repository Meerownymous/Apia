namespace Apia.Tests.Foreign;

/// <summary>Title as the content of an HTTP request.</summary>
// Breaks the rules on purpose: stands for a result of an app without Strictify. No model for our code.
#pragma warning disable STRICT1003
public sealed class TitleContent(string title) : StringContent(title);
#pragma warning restore STRICT1003
