namespace Apia.Memory.Blobs;

/// <summary>Content made of functions.</summary>
public abstract class ContentEnvelope(Func<Task<Stream>> stream, Func<IContents, Guid, Task> writeTo) : IContent
{
    /// <summary>Content that writes its stream to the contents.</summary>
    public ContentEnvelope(Func<Task<Stream>> stream)
        : this(
            stream,
            async (contents, location) =>
            {
                await using var raw = await stream();
                await contents.Write(location, raw);
            }
        )
    {
    }

    /// <summary>Content that behaves like the given one.</summary>
    public ContentEnvelope(IContent inner) : this(inner.Stream, inner.WriteTo) { }

    public Task<Stream> Stream() => stream();

    public Task WriteTo(IContents contents, Guid location) => writeTo(contents, location);
}
