using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

public sealed class MeasurementIdentity() : IdentityEnvelope<Measurement>(entity => entity.MeasurementId);
