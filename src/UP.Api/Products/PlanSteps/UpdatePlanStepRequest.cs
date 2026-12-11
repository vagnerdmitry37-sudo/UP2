using System.ComponentModel.DataAnnotations;

using UP.Api.Translations;

namespace UP.Api.Products.PlanSteps;

public sealed record UpdatePlanStepRequest(
    Guid Id,
    [Required, MaxLength(50), RegularExpression("^[a-z0-9-]+$")] string Icon,
    [Range(0, 10080)] int? DurationMinutes,
    [Required, LocalizedText(200)] Dictionary<string, string> Title,
    [Required, LocalizedText(2000)] Dictionary<string, string> Description);
