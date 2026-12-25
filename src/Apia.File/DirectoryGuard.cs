using Apia.Memory.Store;

namespace Apia.File;

/// <summary>A turn on a directory that only one caller has at a time, across all memories and processes.</summary>
// Waiting longer than thirty seconds throws TimeoutException.
public sealed class DirectoryGuard(string directory, string name, SemaphoreSlim gate)
    : GuardEnvelope(
        new LambdaGuard(async work =>
        {
            await gate.WaitAsync();
            try
            {
                await using var held = await Held(directory, name);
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

    /// <summary>The open lock file of a turn, once no other caller has it.</summary>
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
                    $"Another holder of {directory} has kept {name} for longer than {LONGEST_WAIT_SECONDS} seconds. A commit "
                    + "or a read of this directory is waiting on it."
                );
            await Task.Delay(MILLISECONDS_BETWEEN_TRIES);
            waitedTime += TimeSpan.FromMilliseconds(MILLISECONDS_BETWEEN_TRIES);
        }
    }

    /// <summary>The lock file, opened for this caller only, or default while another caller has it.</summary>
    private static FileStream? Opened(string path)
    {
        FileStream? stream;
        try
        {
            stream = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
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
