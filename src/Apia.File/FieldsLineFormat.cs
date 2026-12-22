using OneOf;

namespace Apia.File;

/// <summary>Fields of any text as one line, a tab between them and an escape for each tab or line break within one.</summary>
public sealed class FieldsLineFormat() : LineFormatEnvelope<IReadOnlyList<string>>(
    fields =>
        string.Join(
            '\t',
            fields.Select(Escaped)
        ),
    line =>
        line.Contains(ESCAPE)
            ? Fields(
                line.Split('\t')
            )
            : line.Split('\t')
)
{
    // A control character, which no usual path holds. So a line that an earlier version wrote reads as it did there.
    private const char ESCAPE = '\u001b';
    // The letters behind an escape, each at the place of the character it stands for.
    private const string ESCAPE_LETTERS = "etnr";
    private const string ESCAPED_CHARACTERS = "\u001b\t\n\r";

    /// <summary>The field with a letter behind an escape in place of each character that would end it.</summary>
    private static string Escaped(string field) =>
        // The escape itself goes first, so the ones added here stay as they are.
        NeedsEscape(field)
            ? ESCAPED_CHARACTERS
                .Zip(ESCAPE_LETTERS)
                .Aggregate(
                    field,
                    (text, escape) => text.Replace($"{escape.First}", $"{ESCAPE}{escape.Second}")
                )
            : field;

    /// <summary>Whether the field holds a character that a line cannot hold within a field.</summary>
    private static bool NeedsEscape(string field) =>
        field.AsSpan()
            .IndexOfAny(ESCAPED_CHARACTERS) >= 0;

    /// <summary>The fields as they were ahead of escaping, or <see cref="None"/> where an escape has no known letter.</summary>
    private static OneOf<IReadOnlyList<string>, None> Fields(IReadOnlyList<string> escapedFields) =>
        escapedFields.All(field =>
            field.Split(ESCAPE)
                .Skip(1)
                .All(part => part.Length > 0 && ESCAPE_LETTERS.Contains(part[0]))
        )
            ? escapedFields.Select(Unescaped)
                .ToArray()
            : new None(typeof(IReadOnlyList<string>));

    /// <summary>The field with the character each escape stands for.</summary>
    private static string Unescaped(string field) =>
        string.Concat(
            field.Split(ESCAPE)
                .Select((part, at) => at == 0 ? part : $"{ESCAPED_CHARACTERS[ESCAPE_LETTERS.IndexOf(part[0])]}{part[1..]}")
        );
}
