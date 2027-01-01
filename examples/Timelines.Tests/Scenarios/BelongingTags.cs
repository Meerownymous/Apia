using Apia.Test.Shared.Planting;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Tags;

namespace Timelines.Tests.Scenarios;

/// <summary>Tags on the post they belong to.</summary>
public sealed class BelongingTags(params string[] labels)
    : BelongingEnvelope<Post>(post =>
        new Scenario(
            labels
                .Select(label =>
                    new PlantableEntity<Tag>(new Tag(Guid.NewGuid(), post.PostId, post.OwnerId, label))
                ).ToArray<IPlantable>()
        )
    );
