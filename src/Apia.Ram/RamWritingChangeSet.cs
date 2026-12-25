namespace Apia.Ram;

/// <summary>A change set in this process, which only one task may use at a time.</summary>
public sealed class RamWritingChangeSet : WritingChangeSetEnvelope
{
    /// <summary>A change set with nothing staged yet.</summary>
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
