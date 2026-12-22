using Apia.Memory.Blueprint;
using Apia.Memory.Store;

namespace Apia.Tests.Backend;

/// <summary>The given features, behind each common one of a kind they lack.</summary>
public sealed class JoinedFeatures(IReadOnlyCollection<IFeature> commonFeatures, IReadOnlyCollection<IFeature> given)
    : ReadOnlyCollectionEnvelope<IFeature>(() =>
        // A feature of one kind twice would imprint the store of posts twice, and raise its count twice.
        [
            .. commonFeatures.Where(feature => !given.Any(each => AreOfOneKind(feature, each))),
            .. given
        ]
    )
{
    private static bool AreOfOneKind(IFeature one, IFeature other) =>
        // A feature has no name but that of its class.
#pragma warning disable STRICT1022
        one.GetType() == other.GetType();
#pragma warning restore STRICT1022
}
