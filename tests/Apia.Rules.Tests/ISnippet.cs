namespace Apia.Rules.Tests;

/// <summary>A piece of C# that a rule reads.</summary>
public interface ISnippet
{
    /// <summary>The whole code of the piece, as it compiles.</summary>
    string Code();
}
