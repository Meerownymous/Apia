namespace Apia.Rules;

/// <summary>A fact about the code, which holds or does not.</summary>
public interface IFact
{
    /// <summary>Whether the fact holds.</summary>
    bool Holds();
}
