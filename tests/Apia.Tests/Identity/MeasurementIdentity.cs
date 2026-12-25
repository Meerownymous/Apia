using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>The identity of a measurement, which is its MeasurementId.</summary>
public sealed class MeasurementIdentity() : IdentityEnvelope<Measurement>(entity => entity.MeasurementId);
