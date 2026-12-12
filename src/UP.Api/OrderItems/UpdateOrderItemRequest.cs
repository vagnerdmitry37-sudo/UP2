using System.ComponentModel.DataAnnotations;

namespace UP.Api.OrderItems;

public sealed record UpdateOrderItemRequest(
    Guid Id,
    Guid ProductId,
    DateOnly DepartureDate,
    TimeOnly DepartureTime,
    [Range(1, 100)] int Passengers,
    Guid? MeetingPointId = null,
    [Required(AllowEmptyStrings = true), MaxLength(300)] string PickupAddress = "",
    [Required(AllowEmptyStrings = true), MaxLength(300)] string DropoffAddress = "",
    [Required(AllowEmptyStrings = true), MaxLength(1000)] string Notes = "");
