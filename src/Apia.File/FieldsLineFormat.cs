using OneOf;

namespace Apia.File;

/// <summary>Fields of any text as one line, a tab between them and an escape for each tab or line break within one.</summary>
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
    // A control character, which no usual path holds. So a line that an earlier version wrote reads as it did there.
    private const char ESCAPE_CHARACTER = '\u001b';
    // The letters behind an escape character: e for itself, t for a tab, n for a newline, r for a carriage return.
    private const string ESCAPE_LETTERS = "etnr";

    /// <summary>The field with a letter behind an escape character for each character that would end it.</summary>
    private static string Escaped(string field) =>
        // The escape character itself goes first, so the ones added here stay as they are.
        field.Replace("\u001b", "\u001be")
            .Replace("\t", "\u001bt")
            .Replace("\n", "\u001bn")
            .Replace("\r", "\u001br");

    /// <summary>Whether the field holds an escape character, a tab or a line break.</summary>
    // One look at a field in place of four, for a merge can write a line for each of many thousand entities.
    private static bool NeedsEscaping(string field) =>
        field.AsSpan()
            .IndexOfAny("\u001b\t\n\r") >= 0;

    /// <summary>The fields these escaped ones spell, or <see cref="None"/> where an escape has no known letter.</summary>
    private static OneOf<IReadOnlyList<string>, None> Unescaped(IReadOnlyList<string> escapedFields) =>
        escapedFields.All(field =>
            field.Split(ESCAPE_CHARACTER)
                .Skip(1)
                .All(part => part.Length > 0 && ESCAPE_LETTERS.Contains(part[0]))
        )
            ? escapedFields.Select(Unescaped)
                .ToArray()
            : new None(typeof(IReadOnlyList<string>));

    /// <summary>The field with the character each escape stands for.</summary>
    private static string Unescaped(string escapedField) =>
        // The escape character itself goes last, so none that it leaves is taken for an escape.
        escapedField.Replace("\u001br", "\r")
            .Replace("\u001bn", "\n")
            .Replace("\u001bt", "\t")
            .Replace("\u001be", "\u001b");
}
