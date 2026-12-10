namespace Apia.Ram;

/// <summary>A change set kept in the process, for one task at a time.</summary>
public sealed class RamWritingChangeSet : IWritingChangeSet
{
    private readonly List<IWriting> writings = new();

    public void Stage(IWriting writing) => writings.Add(writing);

    public async Task Publish()
    {
        try
        {
            foreach (var writing in writings)
                await writing.Write();
        }
        finally
        {
            writings.Clear();
        }
    }

    public Task Discard()
    {
        writings.Clear();
        return Task.CompletedTask;
    }
}
