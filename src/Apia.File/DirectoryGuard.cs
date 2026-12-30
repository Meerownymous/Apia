using OneOf;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>Turn to use a directory, for one caller at a time, across memories and processes.</summary>
// Throws TimeoutException if the lock file is still taken after thirty seconds.
public sealed class DirectoryGuard(string directory, string name, SemaphoreSlim gate)
    : GuardEnvelope(
        new LambdaGuard(async work =>
        {
            await gate.WaitAsync();
            try
            {
                await using var held = await LockFileOrThrow(directory, name);
                await work();
            }
            finally
            {
                gate.Release();
            }
        })
    )
{
    private const int LONGEST_WAIT_SECONDS = 30;
    private const int MILLISECONDS_BETWEEN_TRIES = 5;

    private static async Task<FileStream> LockFileOrThrow(string directory, string name)
    {
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, name);
        var waitedTime = TimeSpan.Zero;
        while (true)
        {
            if (LockFileOrNone(path) is { Value: FileStream held })
                return held;
            if (waitedTime.TotalSeconds >= LONGEST_WAIT_SECONDS)
                throw new TimeoutException(
                    $"Another holder of {directory} has kept {name} for longer than {LONGEST_WAIT_SECONDS} seconds. A commit "
                    + "or a read of this directory is waiting on it."
                );
            await Task.Delay(MILLISECONDS_BETWEEN_TRIES);
            waitedTime += TimeSpan.FromMilliseconds(MILLISECONDS_BETWEEN_TRIES);
        }
    }

    private static OneOf<FileStream, None> LockFileOrNone(string path)
    {
        OneOf<FileStream, None> stream;
        try
        {
            stream = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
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
