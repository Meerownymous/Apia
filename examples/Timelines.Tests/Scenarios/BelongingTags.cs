using Apia.Test.Shared.Seeding;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Tags;

namespace Timelines.Tests.Scenarios;

/// <summary>Tags with the given labels, on the post that they belong to.</summary>
public sealed class BelongingTags(params string[] labels)
    : BelongingEnvelope<Post>(post =>
        new Scenario(
            labels
                .Select(label =>
                    new Seed<Tag>(
                        new Tag(Guid.NewGuid(), post.PostId, post.OwnerId, label)
                    )
                ).ToArray<IPlantable>()
        )
    );
