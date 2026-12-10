namespace Apia.Test.Shared.Seeding;

/// <summary>A belonging that the given function makes for its owner.</summary>
public abstract class BelongingEnvelope<T>(Func<T, IPlantable> ownerAsBelonging) : IBelonging<T>
{
    /// <summary>The belonging that answers as the one given.</summary>
    public BelongingEnvelope(IBelonging<T> inner) : this(inner.Of) { }

    public IPlantable Of(T owner) => ownerAsBelonging(owner);
}
