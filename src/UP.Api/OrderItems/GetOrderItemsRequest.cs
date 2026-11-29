using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Mvc;

namespace UP.Api.OrderItems;

public sealed record GetOrderItemsRequest(
    [property: FromQuery(Name = "first")][Range(0, int.MaxValue)] int First = 0,
    [property: FromQuery(Name = "rows")][Range(1, GetOrderItemsRequest.MaxRows)] int Rows = GetOrderItemsRequest.DefaultRows)
{
    public const int DefaultRows = 50;
    public const int MaxRows = 200;
}
