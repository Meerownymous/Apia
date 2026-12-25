namespace Apia.Test.Shared.Seeding;

/// <summary>Belonging made of a function.</summary>
public abstract class BelongingEnvelope<T>(Func<T, IPlantable> ownerAsBelonging) : IBelonging<T>
{
    public BelongingEnvelope(IBelonging<T> inner) : this(inner.Of) { }

    public IPlantable Of(T owner) => ownerAsBelonging(owner);
}
