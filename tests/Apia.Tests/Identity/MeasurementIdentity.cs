using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>The identity of a measurement, given by its measurement id.</summary>
public sealed class MeasurementIdentity() : IdentityEnvelope<Measurement>(entity => entity.MeasurementId);
