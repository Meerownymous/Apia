namespace Apia.Tests.Foreign;

/// <summary>Title as the content of an HTTP request.</summary>
// This breaks the rules on purpose, because it stands for a result from an app without Snippers. Don't use it as a model
// for our code.
#pragma warning disable SNIP1003_InterfaceRequired
public sealed class TitleContent(string title) : StringContent(title);
#pragma warning restore SNIP1003_InterfaceRequired
