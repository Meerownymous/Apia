using Apia.Memory.Blueprint;
using Apia.Memory.Store;

namespace Apia.Tests.Backend;

/// <summary>The given features, and before them each common feature whose kind is missing among them.</summary>
public sealed class JoinedFeatures(IReadOnlyCollection<IFeature> commonFeatures, IReadOnlyCollection<IFeature> given)
    : ReadOnlyCollectionEnvelope<IFeature>(() =>
        // If a kind of feature came twice, it would imprint the store of posts twice and raise its count twice.
        [
            .. commonFeatures.Where(feature => !given.Any(each => AreOfOneKind(feature, each))),
            .. given
        ]
    )
{
    private static bool AreOfOneKind(IFeature one, IFeature other) =>
        // Only its class tells which kind of feature it is.
#pragma warning disable STRICT1022
        one.GetType() == other.GetType();
#pragma warning restore STRICT1022
}
