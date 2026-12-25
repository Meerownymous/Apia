namespace Timelines.UseCases.Posts;

/// <summary>Kind of text a post has.</summary>
public enum PostKind
{
    /// <summary>Name of a place.</summary>
    Place,

    /// <summary>Absolute web address.</summary>
    Link,

    /// <summary>Any other text.</summary>
    Text
}
