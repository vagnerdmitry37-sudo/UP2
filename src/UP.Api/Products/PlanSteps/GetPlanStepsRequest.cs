using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Mvc;

namespace UP.Api.Products.PlanSteps;

public sealed record GetPlanStepsRequest(
    [property: FromQuery(Name = "first")][Range(0, int.MaxValue)] int First = 0,
    [property: FromQuery(Name = "rows")][Range(1, GetPlanStepsRequest.MaxRows)] int Rows = GetPlanStepsRequest.DefaultRows)
{
    public const int DefaultRows = 50;
    public const int MaxRows = 200;
}
