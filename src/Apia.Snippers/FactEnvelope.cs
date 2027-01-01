using System;

namespace Apia.Snippers;

/// <summary>Fact made of a function.</summary>
public abstract class FactEnvelope(Func<bool> holds) : IFact
{
    /// <summary>Fact that behaves like the given one.</summary>
    public FactEnvelope(IFact inner) : this(inner.Holds) { }

    public bool Holds() => holds();
}
