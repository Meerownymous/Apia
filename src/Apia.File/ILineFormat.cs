using OneOf;

namespace Apia.File;

/// <summary>Values as text, each on one line.</summary>
public interface ILineFormat<T>
{
    /// <summary>Value as a line, without its line break.</summary>
    string Line(T value);

    /// <summary>Value that a line stands for, or None.</summary>
    OneOf<T, None> Value(string line);
}
