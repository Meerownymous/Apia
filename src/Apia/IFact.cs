namespace Apia;

/// <summary>A fact that holds or fails.</summary>
public interface IFact
{
    /// <summary>Whether the fact holds.</summary>
    bool Holds();
}
