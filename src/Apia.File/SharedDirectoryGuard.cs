using Apia.Memory.Store;

namespace Apia.File;

/// <summary>A turn on a directory that many callers have at the same time.</summary>
// It waits for a DirectoryGuard of the same name. Waiting longer than thirty seconds throws TimeoutException.
public sealed class SharedDirectoryGuard(string directory, string name)
    : GuardEnvelope(
        new LambdaGuard(async work =>
        {
            await using var held = await Held(directory, name);
            await work();
        })
    )
{
    private const int LONGEST_WAIT_SECONDS = 30;
    private const int MILLISECONDS_BETWEEN_TRIES = 5;

    /// <summary>The open lock file of a turn, once no caller has it alone.</summary>
    private static async Task<FileStream> Held(string directory, string name)
    {
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, name);
        var waitedTime = TimeSpan.Zero;
        while (true)
        {
            if (Opened(path) is { } held)
                return held;
            if (waitedTime.TotalSeconds >= LONGEST_WAIT_SECONDS)
                throw new TimeoutException(
                    $"A sole holder of {directory} has kept {name} for longer than {LONGEST_WAIT_SECONDS} seconds. A read of "
                    + "this directory is waiting on it."
                );
            await Task.Delay(MILLISECONDS_BETWEEN_TRIES);
            waitedTime += TimeSpan.FromMilliseconds(MILLISECONDS_BETWEEN_TRIES);
        }
    }

    /// <summary>
    /// The lock file, opened together with other shared callers, or default while one caller has it alone.
    /// </summary>
    private static FileStream? Opened(string path)
    {
        FileStream? stream;
        try
        {
            stream = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite);
        }
        catch (IOException)
        {
            stream = default;
        }
        catch (UnauthorizedAccessException)
        {
            stream = default;
        }
        return stream;
    }
}
