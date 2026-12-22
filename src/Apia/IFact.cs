namespace Apia;

/// <summary>A fact, which holds or does not.</summary>
public interface IFact
{
    /// <summary>Whether the fact holds.</summary>
    bool Holds();
}
