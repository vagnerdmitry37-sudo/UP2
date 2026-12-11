using System.ComponentModel.DataAnnotations;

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
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public ActionResult<ReferenceDataResponse> Get(
        [FromQuery, EnumDataType(typeof(InterfaceLanguage))] InterfaceLanguage language = InterfaceLanguage.English) => Ok(new ReferenceDataResponse(
        [.. Enum.GetValues<ProductType>().Select(type => new ProductTypeOption(type, type.Label(language)))],
        [.. Enum.GetValues<ProductStatus>().Select(status => new ProductStatusOption(status, status.Label(language)))],
        [.. Enum.GetValues<OrderStatus>().Select(status => new OrderStatusOption(status, status.Label(language)))],
        [.. Enum.GetValues<Theme>().Select(theme => new ThemeOption(theme, theme.Label(language)))],
        [.. WeekDays.MondayFirst.Select(day => new DayOfWeekOption(day, day.Label(language), (int)day))],
        [.. Enum.GetValues<ScheduleAvailability>().Select(availability => new ScheduleAvailabilityOption(
            availability,
            availability.Label(language)))],
        [.. Enum.GetValues<UserStatus>().Select(status => new UserStatusOption(status, status.Label(language)))],
        [.. Enum.GetValues<InterfaceLanguage>().Select(option => new InterfaceLanguageOption(option, option.Label(language)))]));
}
