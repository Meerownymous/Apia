namespace Timelines.UseCases.Posts;

/// <summary>What a post remembers.</summary>
public enum PostKind
{
    /// <summary>A place, named by its content.</summary>
    Place,

    /// <summary>A link, whose content is an absolute web address.</summary>
    Link,

    /// <summary>A text, whose content is the text itself.</summary>
    Text,

    /// <summary>An image, whose content is its caption and whose picture is the image that the blob id of the post names.</summary>
    Image,

    /// <summary>A video, whose content is its caption and whose footage is the video that the blob id of the post names.</summary>
    Video
}
