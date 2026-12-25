namespace Apia.Ram;

/// <summary>Change set in this process, for one task at a time.</summary>
public sealed class RamWritingChangeSet : WritingChangeSetEnvelope
{
    /// <summary>Change set with nothing staged.</summary>
    public RamWritingChangeSet()
        : this(
            new List<IWriting>()
        )
    {
    }

    private RamWritingChangeSet(List<IWriting> writings)
        : base(
            writings.Add,
            async () =>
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
            },
            () =>
            {
                writings.Clear();
                return Task.CompletedTask;
            }
        )
    {
    }
}
