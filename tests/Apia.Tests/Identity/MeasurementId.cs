using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

public sealed class MeasurementId() : IdentityEnvelope<Measurement>(
    new AsIdentity<Measurement>(entity => entity.MeasurementId)
);
