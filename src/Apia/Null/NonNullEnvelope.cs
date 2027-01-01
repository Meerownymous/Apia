namespace Apia.Null;

/// <summary>Value that is never null, made of a function.</summary>
public abstract class NonNullEnvelope<T>(Func<T> value) : INonNull<T>
{
    public T Value() => value();
}
