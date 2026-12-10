using Apia.Test.Shared.Seeding;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Tags;

namespace Timelines.Tests.Scenarios;

/// <summary>A tag for each label on the post it belongs to.</summary>
public sealed class LabelsOfPost(params string[] labels)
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
