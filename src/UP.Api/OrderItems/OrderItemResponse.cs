using UP.Domain.Products;

namespace UP.Api.OrderItems;

public sealed record OrderItemResponse(
    Guid Id,
    Guid ProductId,
    ProductType ProductType,
    string ProductName,
    decimal UnitPrice,
    DateOnly DepartureDate,
    TimeOnly DepartureTime,
    DateTimeOffset StartsAt,
    int Passengers,
    Guid? MeetingPointId,
    string PickupAddress,
    string DropoffAddress,
    string Notes,
    decimal TotalPrice);
