using Apia;
using Apia.Memory;
using Timelines.Entities;
using Timelines.UseCases.TaggingPost;

namespace Timelines.Tests.Given;

/// <summary>A tag on the post, put there through the use case.</summary>
public sealed class GivenTag(IMemory memory, Post post, string label) : IGiven<Tag>
{
    public async Task<Tag> Result()
        => await new PostTagging(memory.Branches())
                .Run(new TagPost(post.OwnerId, post.PostId, label))
        
            .Match(
                tag => tag,
                missing => throw new InvalidOperationException($"The post {missing.PostId} is missing."),
                unacceptable => throw new InvalidOperationException(unacceptable.Reason),
                stale => throw new InvalidOperationException("Tagging went stale.")
            );
}
