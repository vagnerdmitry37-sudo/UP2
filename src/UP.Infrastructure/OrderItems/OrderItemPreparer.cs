using System.Globalization;

using Microsoft.EntityFrameworkCore;

using UP.Application.OrderItems;
using UP.Application.Orders;
using UP.Domain.Orders;
using UP.Domain.Products;
using UP.Domain.Schedules;
using UP.Domain.Translations;
using UP.Infrastructure.Persistence;

namespace UP.Infrastructure.OrderItems;

internal static class OrderItemPreparer
{
    public static async Task<OrderItemsResult?> PrepareAsync(
        AppDbContext dbContext,
        IReadOnlyList<OrderItem> items,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        List<Guid> productIds = [.. items.Select(item => item.ProductId).Distinct()];
        string defaultLanguageCode = await dbContext.ContentLanguages
            .Where(language => language.IsDefault)
            .Select(language => language.Code)
            .FirstOrDefaultAsync(cancellationToken) ?? string.Empty;
        Dictionary<Guid, OrderedProduct> products = await dbContext.Products
            .AsNoTracking()
            .Where(product => productIds.Contains(product.Id))
            .Select(product => new OrderedProduct(
                product.Id,
                product.Type,
                product.Name,
                product.Prices
                    .Where(price => price.Currency!.IsBase)
                    .Select(price => (decimal?)price.Amount)
                    .FirstOrDefault(),
                product.MeetingPoints.Select(link => link.MeetingPointId).ToList()))
            .ToDictionaryAsync(product => product.Id, cancellationToken);

        List<Guid> missingIds = [.. productIds.Where(id => !products.ContainsKey(id))];
        if (missingIds.Count > 0)
        {
            return Error(OrderError.ProductNotFound, $"Products not found: {string.Join(", ", missingIds)}");
        }

        Dictionary<Guid, Schedule> schedules = await dbContext.Schedules
            .AsNoTracking()
            .Where(schedule => productIds.Contains(schedule.ProductId))
            .ToDictionaryAsync(schedule => schedule.ProductId, cancellationToken);

        foreach (OrderItem item in items)
        {
            OrderedProduct product = products[item.ProductId];
            string productName = TranslatedTexts.InLanguage(product.Name, defaultLanguageCode);

            if (product.BasePrice is not decimal unitPrice)
            {
                return Error(OrderError.ProductHasNoPrice, $"{productName} has no price in the base currency.");
            }

            if (!schedules.TryGetValue(product.Id, out Schedule? schedule))
            {
                return Error(OrderError.ProductHasNoSchedule, $"{productName} has no schedule.");
            }

            DateTimeOffset startsAt = PragueTime(item.DepartureDate, item.DepartureTime);
            if (startsAt <= now)
            {
                return Error(
                    OrderError.StartsInPast,
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"{item.DepartureDate:yyyy-MM-dd} {item.DepartureTime:HH:mm} is in the past."));
            }

            if (!IsDeparture(schedule, item.DepartureDate, item.DepartureTime))
            {
                return Error(
                    OrderError.NotADeparture,
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"{productName} has no departure on {item.DepartureDate:yyyy-MM-dd} at {item.DepartureTime:HH:mm}."));
            }

            string? pickupError = PickupError(item, product, productName);
            if (pickupError is not null)
            {
                return Error(OrderError.InvalidPickup, pickupError);
            }

            item.Id = Guid.CreateVersion7();
            item.ProductType = product.Type;
            item.ProductName = productName;
            item.UnitPrice = unitPrice;
            item.StartsAt = startsAt;
            item.TotalPrice = OrderItemPricing.TotalPrice(product.Type, unitPrice, item.Passengers);
        }

        return null;
    }

    private static DateTimeOffset PragueTime(DateOnly date, TimeOnly time)
    {
        DateTime localStart = date.ToDateTime(time);
        return new DateTimeOffset(localStart, ScheduleTimeZone.Prague.GetUtcOffset(localStart)).ToUniversalTime();
    }

    private static bool IsDeparture(Schedule schedule, DateOnly date, TimeOnly time) =>
        ScheduleDepartures.Between(schedule, date, date)
            .Any(departure => departure.Time is null || departure.Time == time);

    private static string? PickupError(OrderItem item, OrderedProduct product, string productName)
    {
        bool hasPickupAddress = !string.IsNullOrWhiteSpace(item.PickupAddress);
        bool hasDropoffAddress = !string.IsNullOrWhiteSpace(item.DropoffAddress);

        if (ProductTypeRules.Pickup(product.Type) == PickupKind.MeetingPoint)
        {
            if (item.MeetingPointId is not Guid meetingPointId || !product.MeetingPointIds.Contains(meetingPointId))
            {
                return $"{productName} starts at a meeting point: choose one of its meeting points.";
            }

            if (hasPickupAddress || hasDropoffAddress)
            {
                return $"{productName} starts at a meeting point, so it has no pickup or drop-off address.";
            }

            return null;
        }

        if (item.MeetingPointId is not null)
        {
            return $"{productName} picks customers up at their address, so it has no meeting point.";
        }

        if (!hasPickupAddress)
        {
            return $"Enter the pickup address for {productName}.";
        }

        bool needsDropoff = ProductTypeRules.NeedsDropoff(product.Type);
        if (needsDropoff && !hasDropoffAddress)
        {
            return $"Enter the drop-off address for {productName}.";
        }

        if (!needsDropoff && hasDropoffAddress)
        {
            return $"{productName} has no drop-off address.";
        }

        return null;
    }

    private static OrderItemsResult Error(OrderError error, string detail) => new([], error, detail);

    private sealed record OrderedProduct(
        Guid Id,
        ProductType Type,
        Dictionary<string, string> Name,
        decimal? BasePrice,
        List<Guid> MeetingPointIds);
}
