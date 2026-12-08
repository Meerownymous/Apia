namespace Timelines.UseCases.Posts;

/// <summary>What a post remembers.</summary>
public enum PostKind
{
    /// <summary>A place, named by its content.</summary>
    Place,

    /// <summary>A link, whose content is an absolute web address.</summary>
    Link,

    /// <summary>A text, whose content is the text itself.</summary>
    Text
}
