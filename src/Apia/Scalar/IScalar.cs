namespace Apia.Scalar;

/// <summary>Single value.</summary>
public interface IScalar<out T>
{
    /// <summary>The value.</summary>
    T Value();
}
