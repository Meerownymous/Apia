namespace Apia.Rules;

/// <summary>A fact about the code, which holds or does not.</summary>
// An analyzer targets netstandard2.0 and cannot reference Apia, so this stands beside Apia.IFact.
public interface IFact
{
    /// <summary>Whether the fact holds.</summary>
    bool Holds();
}
