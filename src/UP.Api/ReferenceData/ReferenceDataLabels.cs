using UP.Domain.MvpSchedules;
using UP.Domain.Orders;
using UP.Domain.Products;
using UP.Domain.Settings;

namespace UP.Api.ReferenceData;

internal static class ReferenceDataLabels
{
    public static string Label(this ProductType type) => type switch
    {
        ProductType.GroupExcursion => "Group excursion",
        ProductType.IndividualExcursion => "Individual excursion",
        ProductType.IndividualTransfer => "Individual transfer",
        ProductType.GroupTransfer => "Group transfer",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
    };

    public static string Label(this ProductStatus status) => status switch
    {
        ProductStatus.Draft => "Draft",
        ProductStatus.Published => "Published",
        ProductStatus.Archived => "Archived",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
    };

    public static string Label(this PricingType pricingType) => pricingType switch
    {
        PricingType.PerPerson => "Per person",
        PricingType.PerGroup => "Per group",
        PricingType.PerVehicle => "Per car",
        _ => throw new ArgumentOutOfRangeException(nameof(pricingType), pricingType, null),
    };

    public static string Label(this OrderStatus status) => status switch
    {
        OrderStatus.Pending => "Pending",
        OrderStatus.Confirmed => "Confirmed",
        OrderStatus.Cancelled => "Cancelled",
        OrderStatus.Completed => "Completed",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
    };

    public static string Label(this Theme theme) => theme switch
    {
        Theme.Light => "Light",
        Theme.Dark => "Dark",
        Theme.System => "System",
        _ => throw new ArgumentOutOfRangeException(nameof(theme), theme, null),
    };

    public static string Label(this DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "Monday",
        DayOfWeek.Tuesday => "Tuesday",
        DayOfWeek.Wednesday => "Wednesday",
        DayOfWeek.Thursday => "Thursday",
        DayOfWeek.Friday => "Friday",
        DayOfWeek.Saturday => "Saturday",
        DayOfWeek.Sunday => "Sunday",
        _ => throw new ArgumentOutOfRangeException(nameof(day), day, null),
    };

    public static string Label(this MvpScheduleAvailability availability) => availability switch
    {
        MvpScheduleAvailability.EveryDay => "Every day",
        MvpScheduleAvailability.Weekdays => "Selected weekdays",
        MvpScheduleAvailability.Dates => "Specific dates",
        _ => throw new ArgumentOutOfRangeException(nameof(availability), availability, null),
    };
}
