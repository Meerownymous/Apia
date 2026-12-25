using OneOf;

namespace Apia.File;

/// <summary>Moves, erasures and deletions of files as lines, whose first field names the kind of step.</summary>
public sealed class StepLineFormat(ILineFormat<IReadOnlyList<string>> fieldsFormat)
    : LineFormatEnvelope<OneOf<PendingMove, Erasure, Leftover>>(
        step =>
            fieldsFormat.Line(
                Fields(step)
            ),
        line =>
            fieldsFormat.Value(line)
                .Match(Step, none => none)
    )
{
    /// <summary>The steps as lines of escaped fields.</summary>
    public StepLineFormat() : this(new FieldsLineFormat()) { }

    /// <summary>The fields of a step.</summary>
    private static string[] Fields(OneOf<PendingMove, Erasure, Leftover> step) =>
        step.Match<string[]>(
            move => ["M", move.Pending, move.Target],
            erasure => ["E", erasure.File, $"{erasure.Offset}", $"{erasure.Length}", erasure.Waiting.Directory, erasure.Waiting.Name, $"{erasure.Waiting.Generation}"],
            leftover => ["L", leftover.File, leftover.Waiting.Directory, leftover.Waiting.Name, $"{leftover.Waiting.Generation}"]
        );

    /// <summary>The step that these fields name, or <see cref="None"/> if they name none.</summary>
    private static OneOf<OneOf<PendingMove, Erasure, Leftover>, None> Step(IReadOnlyList<string> fields) =>
        fields switch
        {
            ["M", var pending, var target] =>
                OneOf<OneOf<PendingMove, Erasure, Leftover>, None>.FromT0(
                    new PendingMove(pending, target)
                ),
            ["E", var file, var offset, var length, var directory, var name, var generation]
                when long.TryParse(offset, out var start) && int.TryParse(length, out var byteCount) && long.TryParse(generation, out var lastGeneration) =>
                OneOf<OneOf<PendingMove, Erasure, Leftover>, None>.FromT0(
                    new Erasure(
                        file,
                        start,
                        byteCount,
                        new Readers(directory, name, lastGeneration)
                    )
                ),
            ["L", var file, var directory, var name, var generation]
                when long.TryParse(generation, out var lastGeneration) =>
                OneOf<OneOf<PendingMove, Erasure, Leftover>, None>.FromT0(
                    new Leftover(
                        file,
                        new Readers(directory, name, lastGeneration)
                    )
                ),
            _ => new None(typeof(OneOf<PendingMove, Erasure, Leftover>))
        };
}
