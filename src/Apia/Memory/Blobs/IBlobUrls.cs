namespace Apia.Memory.Blobs;

/// <summary>Expiring urls to the raw data of blobs.</summary>
public interface IBlobUrls
{
    /// <summary>Url that takes the part of an open upload with this number, counted from zero, in a PUT request.</summary>
    // Throws InvalidOperationException if no upload is open.
    Task<Uri> UploadUrl<TDetails>(IBlob<TDetails> blob, int part);

    /// <summary>Url that gives the raw data with a GET request.</summary>
    // Throws InvalidOperationException until the raw data is complete.
    Task<Uri> DownloadUrl<TDetails>(IBlob<TDetails> blob);
}
