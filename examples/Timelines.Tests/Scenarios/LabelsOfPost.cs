using Apia.Seeding;
using Timelines.UseCases.Posts.Data;
using Timelines.UseCases.Tags.Data;

namespace Timelines.Tests.Scenarios;

/// <summary>A tag for each label on the post it belongs to.</summary>
public sealed class LabelsOfPost(params string[] labels) : IBelonging<Post>
{
    public IPlantable Of(Post post) =>
        new Scenario(
            labels
                .Select(label =>
                    new Seed<Tag>(
                        new Tag(Guid.NewGuid(), post.PostId, post.OwnerId, label)
                    )
                )
                .ToArray<IPlantable>()
        );
}
