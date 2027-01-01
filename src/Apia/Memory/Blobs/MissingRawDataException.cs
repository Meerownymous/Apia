namespace Apia.Memory.Blobs;

/// <summary>Reports that no raw data lies at a location.</summary>
public sealed class MissingRawDataException : InvalidOperationException
{
    public MissingRawDataException(Guid location)
        : base(
            Explanation(location)
        )
    {
    }

    /// <summary>Report with the failure of the storage.</summary>
    public MissingRawDataException(Guid location, Exception inner)
        : base(
            Explanation(location),
            inner
        )
    {
    }

    private static string Explanation(Guid location) =>
        $"No raw data lies under {location}: a commit has replaced or deleted the blob it belonged to "
        + "since that blob was read. Read the blob again.";
}
