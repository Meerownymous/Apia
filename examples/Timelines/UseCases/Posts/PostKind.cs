namespace Timelines.UseCases.Posts;

/// <summary>What the words of a post are.</summary>
public enum PostKind
{
    /// <summary>A place, named by its words.</summary>
    Place,

    /// <summary>A link, whose words are an absolute web address.</summary>
    Link,

    /// <summary>A text, whose words are the text itself.</summary>
    Text
}
