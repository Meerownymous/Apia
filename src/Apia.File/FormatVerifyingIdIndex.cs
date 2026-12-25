namespace Apia.File;

/// <summary>
/// An index of ids that throws InvalidOperationException if an earlier version left files of its entity.
/// </summary>
public sealed class FormatVerifyingIdIndex : IdIndexEnvelope
{
    /// <summary>The given index, refused if a file exists under the name that an earlier version used.</summary>
    public FormatVerifyingIdIndex(string directory, string earlierFileName, IIdIndex inner)
        : this(
            // Once the directory is found clean, it is not checked again. A refused directory is.
            new Lazy<IIdIndex>(
                () => Verified(directory, earlierFileName, inner),
                LazyThreadSafetyMode.PublicationOnly
            )
        )
    {
    }

    private FormatVerifyingIdIndex(Lazy<IIdIndex> verifiedIndex)
        : base(
            ids => verifiedIndex.Value.Places(ids),
            () => verifiedIndex.Value.Entities(),
            (changes, sequence, waitingSequence) => verifiedIndex.Value.MergeSteps(changes, sequence, waitingSequence)
        )
    {
    }

    /// <summary>The index, refused if a file of an earlier version exists.</summary>
    private static IIdIndex Verified(string directory, string earlierFileName, IIdIndex inner)
    {
        // The oldest version kept one JSON file, the next one a file with index and entities, and the last one an index
        // file.
        foreach (var path in
            new[] { "json", "entities", "index" }
                .Select(ending => Path.Combine(directory, $"{earlierFileName}.{ending}"))
        )
            if (System.IO.File.Exists(path))
                throw new InvalidOperationException(
                    $"{path} was written by an earlier version of this "
                    + "backend, which named the files of an entity without its namespace. This one names them by the "
                    + "full name, so that two entities of one name stay apart, and it leaves a file it cannot read "
                    + "where it stands."
                );
        return inner;
    }
}
