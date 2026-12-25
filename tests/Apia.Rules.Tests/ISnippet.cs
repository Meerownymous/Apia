namespace Apia.Rules.Tests;

/// <summary>A piece of C# code that a rule is tested on.</summary>
public interface ISnippet
{
    /// <summary>The whole code, which compiles as it is.</summary>
    string Code();
}
