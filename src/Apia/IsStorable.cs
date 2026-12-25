namespace Apia;

/// <summary>The fact that every backend can store the text and give it back unchanged.</summary>
// A text with a NUL or with half of a surrogate pair cannot be stored everywhere.
public sealed class IsStorable(string text) : FactEnvelope(() => !text.Contains(NUL) && PairsEverySurrogate(text))
{
    private const char NUL = '\0';
    private const char FIRST_SURROGATE = '\ud800';
    private const char LAST_SURROGATE = '\udfff';

    /// <summary>Whether every surrogate of the text is part of a pair.</summary>
    private static bool PairsEverySurrogate(string text) =>
        // Most texts have no surrogate. This search finds that out quickly, for it checks many characters at a time.
        text.AsSpan()
            .IndexOfAnyInRange(FIRST_SURROGATE, LAST_SURROGATE) < 0
        || Enumerable.Range(0, text.Length)
            .All(index =>
                char.IsHighSurrogate(text[index])
                    ? index + 1 < text.Length && char.IsLowSurrogate(text[index + 1])
                    : !char.IsLowSurrogate(text[index]) || index > 0 && char.IsHighSurrogate(text[index - 1])
            );
}
