using Microsoft.AspNetCore.Mvc;

using UP.Domain.MvpSchedules;
using UP.Domain.Orders;
using UP.Domain.Products;
using UP.Domain.Settings;

namespace UP.Api.ReferenceData;

[ApiController]
[Route(ReferenceDataRoutes.Base)]
public sealed class ReferenceDataController : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ReferenceDataResponse>(StatusCodes.Status200OK)]
    public ActionResult<ReferenceDataResponse> Get() => Ok(new ReferenceDataResponse(
        [.. Enum.GetValues<ProductType>().Select(type => new ProductTypeOption(
            type,
            type.Label(),
            ProductTypeRules.PricingType(type),
            ProductTypeRules.MaxMeetingPoints(type)))],
        [.. Enum.GetValues<ProductStatus>().Select(status => new ProductStatusOption(status, status.Label()))],
        [.. Enum.GetValues<PricingType>().Select(pricingType => new PricingTypeOption(pricingType, pricingType.Label()))],
        [.. Enum.GetValues<OrderStatus>().Select(status => new OrderStatusOption(status, status.Label()))],
        [.. Enum.GetValues<Theme>().Select(theme => new ThemeOption(theme, theme.Label()))],
        [.. WeekDays.MondayFirst.Select(day => new DayOfWeekOption(day, day.Label(), (int)day))],
        [.. Enum.GetValues<MvpScheduleAvailability>().Select(availability => new MvpScheduleAvailabilityOption(
            availability,
            availability.Label()))]));
}
