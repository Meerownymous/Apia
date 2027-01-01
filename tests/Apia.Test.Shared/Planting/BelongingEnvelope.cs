namespace Apia.Test.Shared.Planting;

/// <summary>Belonging made of a function.</summary>
public abstract class BelongingEnvelope<T>(Func<T, IPlantable> ownerAsBelonging) : IBelonging<T>
{
    public BelongingEnvelope(IBelonging<T> inner) : this(inner.Of) { }

    public IPlantable Of(T owner) => ownerAsBelonging(owner);
}
