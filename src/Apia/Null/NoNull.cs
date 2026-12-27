namespace Apia.Null;

/// <summary>Given value, or the exception for null.</summary>
public sealed class NoNull<T>(T? value, Func<Exception> exception) : INonNull<T>
{
    public T Value() =>
        new NullFallback<T>(value, () => throw exception())
            .Value();
}
