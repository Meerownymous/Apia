namespace Apia.Snippers.Tests;

/// <summary>Snippet made of a function.</summary>
public abstract class SnippetEnvelope(Func<string> code) : ISnippet
{
    public string Code() => code();
}
