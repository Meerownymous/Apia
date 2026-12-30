using OneOf;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>Turn to use a directory that many callers can have at the same time.</summary>
// It waits while a DirectoryGuard with the same name has its turn, and throws TimeoutException after thirty seconds.
public sealed class SharedDirectoryGuard(string directory, string name)
    : GuardEnvelope(
        new LambdaGuard(async work =>
        {
            await using var held = await SharedFileOrThrow(directory, name);
            await work();
        })
    )
{
    private const int LONGEST_WAIT_SECONDS = 30;
    private const int MILLISECONDS_BETWEEN_TRIES = 5;

    private static async Task<FileStream> SharedFileOrThrow(string directory, string name)
    {
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, name);
        var waitedTime = TimeSpan.Zero;
        while (true)
        {
            if (SharedFileOrNone(path) is { Value: FileStream held })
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

    private static OneOf<FileStream, None> SharedFileOrNone(string path)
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
