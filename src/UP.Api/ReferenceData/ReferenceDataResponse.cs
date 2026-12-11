namespace UP.Api.ReferenceData;

public sealed record ReferenceDataResponse(
    IReadOnlyList<ProductTypeOption> ProductTypes,
    IReadOnlyList<ProductStatusOption> ProductStatuses,
    IReadOnlyList<OrderStatusOption> OrderStatuses,
    IReadOnlyList<ThemeOption> Themes,
    IReadOnlyList<DayOfWeekOption> DaysOfWeek,
    IReadOnlyList<ScheduleAvailabilityOption> ScheduleAvailabilities,
    IReadOnlyList<UserStatusOption> UserStatuses,
    IReadOnlyList<InterfaceLanguageOption> InterfaceLanguages);
