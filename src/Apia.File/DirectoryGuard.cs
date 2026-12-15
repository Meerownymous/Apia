using Apia.Memory.Store;

namespace Apia.File;

/// <summary>
/// A turn on a directory that one caller holds at a time, across memories and processes; a wait of thirty seconds
/// throws TimeoutException.
/// </summary>
/// <param name="name">The lock file the turn is taken through.</param>
/// <param name="gate">The permits for callers inside this process.</param>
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

    /// <summary>The lock file opened for a turn, waited for while another holder keeps it.</summary>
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

    /// <summary>The lock file opened alone, or default while another holder has it.</summary>
    private static FileStream? Opened(string path)
    {
        FileStream? stream;
        try
        {
            stream = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            stream = default;
        }
        return stream;
    }
}
