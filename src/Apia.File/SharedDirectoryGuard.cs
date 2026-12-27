using OneOf;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>Turn on a directory that many callers have at the same time.</summary>
// It waits for a DirectoryGuard of the same name, and throws TimeoutException after thirty seconds.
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

    /// <summary>Lock file of the turn, open once no caller has it alone.</summary>
    private static async Task<FileStream> Held(string directory, string name)
    {
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, name);
        var waitedTime = TimeSpan.Zero;
        while (true)
        {
            if (Opened(path) is { Value: FileStream held })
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

    /// <summary>Lock file, shared with other callers, or None while one has it alone.</summary>
    private static OneOf<FileStream, None> Opened(string path)
    {
        OneOf<FileStream, None> stream;
        try
        {
            stream = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite);
        }
        catch (IOException)
        {
            stream = new None(typeof(FileStream));
        }
        catch (UnauthorizedAccessException)
        {
            stream = new None(typeof(FileStream));
        }
        return stream;
    }
}
