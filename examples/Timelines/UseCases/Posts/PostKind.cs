namespace Timelines.UseCases.Posts;

/// <summary>The kind of text that a post has.</summary>
public enum PostKind
{
    /// <summary>The name of a place.</summary>
    Place,

    /// <summary>An absolute web address.</summary>
    Link,

    /// <summary>Any other text.</summary>
    Text
}
