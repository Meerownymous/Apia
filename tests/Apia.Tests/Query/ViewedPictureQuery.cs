using Apia.Query;
using Apia.Tests.Identity;

namespace Apia.Tests.Query;

/// <summary>A query for the picture with number one, viewed once.</summary>
public sealed class ViewedPictureQuery() : ProjectionQueryEnvelope<ViewedPicture>(
    new TermedProjectionQuery<ViewedPictureQuery.Terms, ViewedPicture>(
        new Terms(),
        (_, _) => Task.FromResult(new ViewedPicture(1, 1))
    )
)
{
    /// <summary>No values, for the picture is always the same.</summary>
    public sealed record Terms;
}
