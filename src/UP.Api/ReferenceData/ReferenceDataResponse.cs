namespace UP.Api.ReferenceData;

public sealed record ReferenceDataResponse(
    IReadOnlyList<ProductTypeOption> ProductTypes,
    IReadOnlyList<PricingTypeOption> PricingTypes,
    IReadOnlyList<OrderStatusOption> OrderStatuses,
    IReadOnlyList<ThemeOption> Themes);
