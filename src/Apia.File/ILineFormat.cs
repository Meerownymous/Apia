using OneOf;

namespace Apia.File;

/// <summary>Values as text, each on one line.</summary>
public interface ILineFormat<T>
{
    /// <summary>The value as a line, without its line break.</summary>
    string Line(T value);

    /// <summary>The value that a line stands for, or <see cref="None"/> if it stands for none.</summary>
    OneOf<T, None> Value(string line);
}
