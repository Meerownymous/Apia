using OneOf;

namespace Apia.File;

/// <summary>Several texts on one line, separated by tabs.</summary>
// Tabs and line breaks inside a text are escaped.
public sealed class FieldsLineFormat() : LineFormatEnvelope<IReadOnlyList<string>>(
    fields =>
        string.Join(
            '\t',
            fields.Any(NeedsEscaping) ? fields.Select(Escaped) : fields
        ),
    line =>
        line.Contains(ESCAPE_CHARACTER)
            ? UnescapedOrNone(
                line.Split('\t')
            )
            : line.Split('\t')
)
{
    private const char ESCAPE_CHARACTER = '\u001b';
    private const string ESCAPE_LETTERS = "etnr";

    private static string Escaped(string field) =>
        field.Replace("\u001b", "\u001be")
            .Replace("\t", "\u001bt")
            .Replace("\n", "\u001bn")
            .Replace("\r", "\u001br");

    private static bool NeedsEscaping(string field) =>
        field.AsSpan()
            .IndexOfAny("\u001b\t\n\r") >= 0;

    private static OneOf<IReadOnlyList<string>, None> UnescapedOrNone(IReadOnlyList<string> escapedFields) =>
        escapedFields.All(field =>
            field.Split(ESCAPE_CHARACTER)
                .Skip(1)
                .All(part => part.Length > 0 && ESCAPE_LETTERS.Contains(part[0]))
        )
            ? escapedFields.Select(Unescaped)
                .ToArray()
            : new None(typeof(IReadOnlyList<string>));

    private static string Unescaped(string escapedField) =>
        escapedField.Replace("\u001br", "\r")
            .Replace("\u001bn", "\n")
            .Replace("\u001bt", "\t")
            .Replace("\u001be", "\u001b");
}
