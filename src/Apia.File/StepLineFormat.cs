using OneOf;

namespace Apia.File;

/// <summary>The steps of a publication as lines, the kind of each in its first field.</summary>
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

    /// <summary>The step these fields name, or <see cref="None"/> where they name none.</summary>
    private static OneOf<OneOf<PendingMove, Erasure, Leftover>, None> Step(IReadOnlyList<string> fields) =>
        fields switch
        {
            ["M", var pending, var target] => AsAnswer(new PendingMove(pending, target)),
            ["E", var file, var offset, var length, var directory, var name, var generation]
                when long.TryParse(offset, out var start) && int.TryParse(length, out var byteCount) && long.TryParse(generation, out var lastGeneration) =>
                AsAnswer(
                    new Erasure(
                        file,
                        start,
                        byteCount,
                        new Readers(directory, name, lastGeneration)
                    )
                ),
            ["L", var file, var directory, var name, var generation]
                when long.TryParse(generation, out var lastGeneration) =>
                AsAnswer(
                    new Leftover(
                        file,
                        new Readers(directory, name, lastGeneration)
                    )
                ),
            _ => new None(typeof(OneOf<PendingMove, Erasure, Leftover>))
        };

    /// <summary>The given step, as the case beside <see cref="None"/>.</summary>
    private static OneOf<OneOf<PendingMove, Erasure, Leftover>, None> AsAnswer(OneOf<PendingMove, Erasure, Leftover> step) => step;
}
