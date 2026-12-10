namespace Apia.Ram;

/// <summary>Writings, staged to be written together.</summary>
public interface IWritingChangeSet
{
    /// <summary>Stages the given writing.</summary>
    void Stage(IWriting writing);

    /// <summary>Writes every staged writing in the order it was staged, and leaves none staged.</summary>
    Task Publish();

    /// <summary>Drops every staged writing unwritten.</summary>
    Task Discard();
}
