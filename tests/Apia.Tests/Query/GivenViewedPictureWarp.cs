using Apia.Query;
using Apia.Tests.Identity;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="ViewedPictureQuery"/> answering the picture of the given number.</summary>
public sealed class GivenViewedPictureWarp(int number)
    : ProjectionWarpEnvelope<ViewedPictureQuery.Terms, ViewedPicture>(
        (_, _, _) => Task.FromResult(new ViewedPicture(number, 1))
    );
