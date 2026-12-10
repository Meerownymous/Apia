using Apia.Memory.Store;

namespace Apia.File;

/// <summary>
/// A turn on a directory that any number of callers hold at once, waiting only while a <see
/// cref="DirectoryGuard"/> of the same name holds it alone; a wait of thirty seconds throws TimeoutException.
/// </summary>
/// <param name="directory">The directory the turn is taken on.</param>
/// <param name="name">The lock file the turn is taken through.</param>
public sealed class SharedDirectoryGuard(string directory, string name) : IGuard
{
    private static readonly TimeSpan LONGEST_WAIT = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan TIME_BETWEEN_TRIES = TimeSpan.FromMilliseconds(5);

    public async Task<TOutcome> Run<TOutcome>(Func<Task<TOutcome>> work)
    {
        await using var held = await Held(
            Path.Combine(directory, name)
        );
        return await work();
    }

    private async Task<FileStream> Held(string path)
    {
        Directory.CreateDirectory(directory);
        var waitedTime = TimeSpan.Zero;
        while (true)
        {
            if (Opened(path) is { } held)
                return held;
            if (waitedTime >= LONGEST_WAIT)
                throw new TimeoutException(
                    $"A sole holder of {directory} has kept {name} for longer than {LONGEST_WAIT}. A read of "
                    + "this directory is waiting on it."
                );
            await Task.Delay(TIME_BETWEEN_TRIES);
            waitedTime += TIME_BETWEEN_TRIES;
        }
    }

    /// <summary>The lock file opened alongside other shared holders, or default while one holds it alone.</summary>
    private static FileStream? Opened(string path)
    {
        FileStream? stream;
        try
        {
            stream = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            stream = default;
        }
        return stream;
    }
}
