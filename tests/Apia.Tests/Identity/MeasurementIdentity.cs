using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>Identity of a measurement: its MeasurementId.</summary>
public sealed class MeasurementIdentity() : IdentityEnvelope<Measurement>(entity => entity.MeasurementId);
