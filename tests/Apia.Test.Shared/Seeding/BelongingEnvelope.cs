namespace Apia.Test.Shared.Seeding;

/// <summary>A belonging whose entities the given function makes for their owner.</summary>
public abstract class BelongingEnvelope<T>(Func<T, IPlantable> ownerAsBelonging) : IBelonging<T>
{
    /// <summary>The belonging that behaves as the given one.</summary>
    public BelongingEnvelope(IBelonging<T> inner) : this(inner.Of) { }

    public IPlantable Of(T owner) => ownerAsBelonging(owner);
}
