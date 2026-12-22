using OneOf;

namespace Apia.File;

/// <summary>Values as text, each on one line.</summary>
public interface ILineFormat<T>
{
    /// <summary>The line a value is written as, without its line break.</summary>
    string Line(T value);

    /// <summary>The value a line spells, or <see cref="None"/> where it spells none.</summary>
    OneOf<T, None> Value(string line);
}
