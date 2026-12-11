using Microsoft.AspNetCore.Mvc;

using UP.Domain.Orders;
using UP.Domain.Products;
using UP.Domain.Schedules;
using UP.Domain.Settings;
using UP.Domain.Users;

namespace UP.Api.ReferenceData;

[ApiController]
[Route(ReferenceDataRoutes.Base)]
public sealed class ReferenceDataController : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ReferenceDataResponse>(StatusCodes.Status200OK)]
    public ActionResult<ReferenceDataResponse> Get() => Ok(new ReferenceDataResponse(
        [.. Enum.GetValues<ProductType>().Select(type => new ProductTypeOption(type, type.Label()))],
        [.. Enum.GetValues<ProductStatus>().Select(status => new ProductStatusOption(status, status.Label()))],
        [.. Enum.GetValues<OrderStatus>().Select(status => new OrderStatusOption(status, status.Label()))],
        [.. Enum.GetValues<Theme>().Select(theme => new ThemeOption(theme, theme.Label()))],
        [.. WeekDays.MondayFirst.Select(day => new DayOfWeekOption(day, day.Label(), (int)day))],
        [.. Enum.GetValues<ScheduleAvailability>().Select(availability => new ScheduleAvailabilityOption(
            availability,
            availability.Label()))],
        [.. Enum.GetValues<UserStatus>().Select(status => new UserStatusOption(status, status.Label()))]));
}
