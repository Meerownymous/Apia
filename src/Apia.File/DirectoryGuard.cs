using Apia;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>
/// One directory, taken alone. A semaphore orders the memories of this process and a lock file
/// orders everything else holding the same directory, so two memories over one directory, and two
/// processes over it, commit one after another, each finding the directory as the one before it left
/// it. The operating system drops the lock file's handle when a process ends, so a process that died
/// holding the directory leaves none behind.
/// </summary>
public sealed class DirectoryGuard(string directory, SemaphoreSlim gate) : IGuard
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    public async Task<TOutcome> Outcome<TOutcome>(Func<Task<TOutcome>> work)
    {
        await gate.WaitAsync();
        try
        {
            await using var held = await Held(Path.Combine(directory, ".apia.turn"));
            return await work();
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<FileStream> Held(string path)
    {
        Directory.CreateDirectory(directory);
        var waited = TimeSpan.Zero;
        while (true)
        {
            if (Opened(path) is { } held)
                return held;
            if (waited >= Patience)
                throw new TimeoutException(
                    $"Another holder of {directory} has kept its turn for longer than {Patience}. A commit "
                    + "or a read of this directory is waiting on it.");
            await Task.Delay(TimeSpan.FromMilliseconds(5));
            waited += TimeSpan.FromMilliseconds(5);
        }
    }

    /// <summary>The exclusively opened lock file, or nothing while another holder has it open.</summary>
    private static FileStream? Opened(string path)
    {
        try
        {
            return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException)
        {
            return default;
        }
        catch (UnauthorizedAccessException)
        {
            return default;
        }
    }
}
