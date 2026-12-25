namespace Apia;

/// <summary>A fact that holds if the given function says so.</summary>
public abstract class FactEnvelope(Func<bool> holds) : IFact
{
    /// <summary>The fact that holds if the given one does.</summary>
    public FactEnvelope(IFact inner) : this(inner.Holds) { }

    public bool Holds() => holds();
}
