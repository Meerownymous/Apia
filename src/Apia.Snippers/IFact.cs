// An analyzer targets netstandard2.0 and cannot reference Apia, so it has this copy of Apia.IFact.
namespace Apia.Snippers;

/// <summary>Fact about code that is either true or false.</summary>
public interface IFact
{
    /// <summary>Whether the fact is true.</summary>
    bool Holds();
}
