namespace Apia;

/// <summary>The fact that every backend gives the text back as it is: it has no NUL and no half of a surrogate pair.</summary>
public sealed class IsStorable(string text) : IFact
{
    private const char NUL = '\0';
    private const char FIRST_SURROGATE = '\ud800';
    private const char LAST_SURROGATE = '\udfff';

    public bool Holds() => !text.Contains(NUL) && PairsEverySurrogate(text);

    /// <summary>Whether every surrogate of the text stands in a pair.</summary>
    private static bool PairsEverySurrogate(string text) =>
        // Most texts hold no surrogate, which this search tells many characters at a time.
        text.AsSpan()
            .IndexOfAnyInRange(FIRST_SURROGATE, LAST_SURROGATE) < 0
        || Enumerable.Range(0, text.Length)
            .All(index =>
                char.IsHighSurrogate(text[index])
                    ? index + 1 < text.Length && char.IsLowSurrogate(text[index + 1])
                    : !char.IsLowSurrogate(text[index]) || index > 0 && char.IsHighSurrogate(text[index - 1])
            );
}
