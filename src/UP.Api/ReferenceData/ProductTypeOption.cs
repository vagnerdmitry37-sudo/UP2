using UP.Domain.Products;

namespace UP.Api.ReferenceData;

public sealed record ProductTypeOption(ProductType Value, string Label, PricingType PricingType, int? MaxMeetingPoints);
