namespace Apia.Null;

/// <summary>Given value, or the exception for null.</summary>
// A third-party API answers null.
#pragma warning disable STRICT1026
public sealed class NoNull<T>(T? value, Func<Exception> exception) : INonNull<T>
#pragma warning restore STRICT1026
{
    public T Value() =>
        new NullFallback<T>(value, () => throw exception())
            .Value();
}
