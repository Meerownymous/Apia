namespace Apia.Tests.Foreign;

/// <summary>Title as the content of an HTTP request.</summary>
// Breaks the rules on purpose: stands for a result of an app without Snippers. No model for our code.
#pragma warning disable SNIP1003_InterfaceRequired
public sealed class TitleContent(string title) : StringContent(title);
#pragma warning restore SNIP1003_InterfaceRequired
