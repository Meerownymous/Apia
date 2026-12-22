using OneOf;

namespace Apia.File;

/// <summary>A line format that answers as the given functions do.</summary>
public abstract class LineFormatEnvelope<T>(Func<T, string> valueAsLine, Func<string, OneOf<T, None>> lineAsValue) : ILineFormat<T>
{
    /// <summary>The line format that answers as the one given.</summary>
    public LineFormatEnvelope(ILineFormat<T> inner) : this(inner.Line, inner.Value) { }

    public string Line(T value) => valueAsLine(value);

    public OneOf<T, None> Value(string line) => lineAsValue(line);
}
