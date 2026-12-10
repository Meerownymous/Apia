using Apia.Test.Shared.Seeding;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Tags;

namespace Timelines.Tests.Scenarios;

/// <summary>Tags of the given labels, belonging to a post.</summary>
public sealed class BelongingTags(params string[] labels)
    : BelongingEnvelope<Post>(post =>
        new Scenario(
            labels
                .Select(label =>
                    new Seed<Tag>(
                        new Tag(Guid.NewGuid(), post.PostId, post.OwnerId, label)
                    )
                )
                .ToArray<IPlantable>()
        )
    );
