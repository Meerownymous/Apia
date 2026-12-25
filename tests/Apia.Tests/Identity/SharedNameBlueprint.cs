using Apia.Memory.Blueprint;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>The blueprint of the two customers that share a name, and of a draft of each.</summary>
public sealed class SharedNameBlueprint() : BlueprintEnvelope(
    new EntityBlueprint<Entities.Sales.Customer>(customer => customer.CustomerId),
    new EntityBlueprint<Entities.Shipping.Customer>(customer => customer.CustomerId),
    new EntityBlueprint<Draft<Entities.Sales.Customer>>(draft => draft.DraftId),
    new EntityBlueprint<Draft<Entities.Shipping.Customer>>(draft => draft.DraftId)
);
