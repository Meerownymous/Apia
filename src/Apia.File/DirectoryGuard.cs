using Apia.Memory.Store;

namespace Apia.File;

/// <summary>
/// A turn on a directory held by one caller at a time across memories and processes, apart from a <see
/// cref="SharedDirectoryGuard"/> of the same name; a process that dies releases it, and a waiting caller throws
/// TimeoutException after thirty seconds.
/// </summary>
/// <param name="directory">The directory the turn is taken on.</param>
/// <param name="name">The lock file the turn is taken through.</param>
/// <param name="gate">The permits for callers inside this process.</param>
public sealed class DirectoryGuard(string directory, string name, SemaphoreSlim gate) : IGuard
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    public async Task<TOutcome> Outcome<TOutcome>(Func<Task<TOutcome>> work)
    {
        await gate.WaitAsync();
        try
        {
            await using var held = await Held(
                Path.Combine(directory, name)
            );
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
                    $"Another holder of {directory} has kept {name} for longer than {Patience}. A commit "
                    + "or a read of this directory is waiting on it."
                );
            await Task.Delay(
                TimeSpan.FromMilliseconds(5)
            );
            waited += TimeSpan.FromMilliseconds(5);
        }
    }

    /// <summary>The lock file opened alone, or default while another holder has it.</summary>
    private static FileStream? Opened(string path)
    {
        FileStream? opened;
        try
        {
            opened = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (Exception refused) when (refused is IOException or UnauthorizedAccessException)
        {
            opened = default;
        }
        return opened;
    }
}
