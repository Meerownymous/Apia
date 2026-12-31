using System.Collections;
using System.Text;

namespace Apia.Azure;

/// <summary>Id of the block for each part.</summary>
// Azure wants all ids of a blob to have the same length.
public sealed class BlockIds(int parts) : IReadOnlyList<string>
{
    public int Count => parts;

    public string this[int part] =>
        part >= 0 && part < parts
            ? Convert.ToBase64String(
                Encoding.ASCII.GetBytes($"{part:D5}")
            )
            : throw new ArgumentOutOfRangeException(nameof(part), part, $"There are {parts} parts at most, counted from 0.");

    public IEnumerator<string> GetEnumerator() =>
        Enumerable.Range(0, parts)
            .Select(part => this[part])
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
