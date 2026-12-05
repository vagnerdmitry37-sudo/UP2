namespace UP.Api.ReferenceData;

public sealed record ReferenceDataResponse(
    IReadOnlyList<ProductTypeOption> ProductTypes,
    IReadOnlyList<ProductStatusOption> ProductStatuses,
    IReadOnlyList<PricingTypeOption> PricingTypes,
    IReadOnlyList<OrderStatusOption> OrderStatuses,
    IReadOnlyList<ThemeOption> Themes,
    IReadOnlyList<DayOfWeekOption> DaysOfWeek,
    IReadOnlyList<MvpScheduleAvailabilityOption> MvpScheduleAvailabilities);
