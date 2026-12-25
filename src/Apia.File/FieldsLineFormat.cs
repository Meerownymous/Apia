using OneOf;

namespace Apia.File;

/// <summary>Several texts as one line, with a tab between them.</summary>
// A tab or line break inside a text is escaped.
public sealed class FieldsLineFormat() : LineFormatEnvelope<IReadOnlyList<string>>(
    fields =>
        string.Join(
            '\t',
            fields.Any(NeedsEscaping) ? fields.Select(Escaped) : fields
        ),
    line =>
        line.Contains(ESCAPE_CHARACTER)
            ? Unescaped(
                line.Split('\t')
            )
            : line.Split('\t')
)
{
    // This is a control character that no usual path has, so lines of earlier versions read the same as before.
    private const char ESCAPE_CHARACTER = '\u001b';
    // The letters behind an escape character: e for itself, t for a tab, n for a newline, r for a carriage return.
    private const string ESCAPE_LETTERS = "etnr";

    /// <summary>
    /// The field, with each character that would end it replaced by an escape character and a letter.
    /// </summary>
    private static string Escaped(string field) =>
        // The escape character is replaced first, so the ones that are added here stay as they are.
        field.Replace("\u001b", "\u001be")
            .Replace("\t", "\u001bt")
            .Replace("\n", "\u001bn")
            .Replace("\r", "\u001br");

    /// <summary>Whether the field holds an escape character, a tab or a line break.</summary>
    private static bool NeedsEscaping(string field) =>
        // One search checks for all four characters at once, for a merge can write a line for each of many thousand
        // entities.
        field.AsSpan()
            .IndexOfAny("\u001b\t\n\r") >= 0;

    /// <summary>The original fields, or <see cref="None"/> if an escape has an unknown letter.</summary>
    private static OneOf<IReadOnlyList<string>, None> Unescaped(IReadOnlyList<string> escapedFields) =>
        escapedFields.All(field =>
            field.Split(ESCAPE_CHARACTER)
                .Skip(1)
                .All(part => part.Length > 0 && ESCAPE_LETTERS.Contains(part[0]))
        )
            ? escapedFields.Select(Unescaped)
                .ToArray()
            : new None(typeof(IReadOnlyList<string>));

    /// <summary>The original field, with each escape replaced by its character.</summary>
    private static string Unescaped(string escapedField) =>
        // The escape character is replaced last, so none that it leaves is taken for an escape.
        escapedField.Replace("\u001br", "\r")
            .Replace("\u001bn", "\n")
            .Replace("\u001bt", "\t")
            .Replace("\u001be", "\u001b");
}
