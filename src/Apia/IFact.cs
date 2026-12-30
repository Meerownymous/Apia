namespace Apia;

/// <summary>Fact that is either true or false.</summary>
public interface IFact
{
    /// <summary>Whether the fact is true.</summary>
    bool Holds();
}
