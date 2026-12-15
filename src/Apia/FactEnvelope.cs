namespace Apia;

/// <summary>A fact that holds as the given function answers.</summary>
public abstract class FactEnvelope(Func<bool> holds) : IFact
{
    /// <summary>The fact that holds as the one given.</summary>
    public FactEnvelope(IFact inner) : this(inner.Holds) { }

    public bool Holds() => holds();
}
