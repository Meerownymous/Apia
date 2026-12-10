using Apia.Blobs;
using Apia.Test.Shared.Seeding;
using Timelines.UseCases.Photos;
using Timelines.UseCases.Posts;

namespace Timelines.Tests.Scenarios;

/// <summary>A JPEG picture of the given raw data, kept as the photo of the post it belongs to.</summary>
public sealed class PhotoOfPost(params byte[] raw)
    : BelongingEnvelope<Post>(post =>
        new Seed<AsBlob<Photo>>(
            new AsBlob<Photo>(
                post.PostId,
                new Photo("image/jpeg"),
                new GivenContent(
                    new MemoryStream(raw)
                )
            )
        )
    );
