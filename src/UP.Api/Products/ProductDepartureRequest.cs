namespace UP.Api.Products;

public sealed record ProductDepartureRequest(DayOfWeek Day, TimeOnly? StartTime);
