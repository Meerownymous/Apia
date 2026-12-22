namespace Apia.File;

/// <summary>An index of ids that throws InvalidOperationException where an earlier version left files of its entity.</summary>
public sealed class FormatVerifyingIdIndex : IdIndexEnvelope
{
    /// <summary>The index beside which no file may stand under the name an earlier version gave the entity.</summary>
    public FormatVerifyingIdIndex(string directory, string earlierName, IIdIndex inner)
        : this(
            // A directory once found clean stays so, and one that was refused is looked at again.
            new Lazy<IIdIndex>(
                () => Verified(directory, earlierName, inner),
                LazyThreadSafetyMode.PublicationOnly
            )
        )
    {
    }

    private FormatVerifyingIdIndex(Lazy<IIdIndex> verified)
        : base(
            ids => verified.Value.Places(ids),
            () => verified.Value.Entities(),
            (changes, sequence, waitingSequence) => verified.Value.MergeSteps(changes, sequence, waitingSequence)
        )
    {
    }

    /// <summary>The index, where no file of an earlier version stands.</summary>
    private static IIdIndex Verified(string directory, string earlierName, IIdIndex inner)
    {
        // The oldest version kept one JSON document, the next one file of index and entities, the last an index.
        foreach (var ending in new[] { "json", "entities", "index" })
            if (System.IO.File.Exists(
                Path.Combine(directory, $"{earlierName}.{ending}")
            ))
                throw new InvalidOperationException(
                    $"{Path.Combine(directory, $"{earlierName}.{ending}")} was written by an earlier version of this "
                    + "backend, which named the files of an entity without its namespace. This one names them by the "
                    + "full name, so that two entities of one name stay apart, and it leaves a file it cannot read "
                    + "where it stands."
                );
        return inner;
    }
}
