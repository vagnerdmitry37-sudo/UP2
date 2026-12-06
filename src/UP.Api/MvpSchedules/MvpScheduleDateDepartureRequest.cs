namespace UP.Api.MvpSchedules;

public sealed record MvpScheduleDateDepartureRequest(DateOnly Date, TimeOnly? DepartureTime);
