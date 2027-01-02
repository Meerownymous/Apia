namespace Apia.Scalar;

/// <summary>Single value, made of a function.</summary>
public abstract class ScalarEnvelope<T>(Func<T> value) : IScalar<T>
{
    public T Value() => value();
}
