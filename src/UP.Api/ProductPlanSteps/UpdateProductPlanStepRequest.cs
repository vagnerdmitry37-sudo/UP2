using System.ComponentModel.DataAnnotations;

using UP.Api.Translations;

namespace UP.Api.ProductPlanSteps;

public sealed record UpdateProductPlanStepRequest(
    Guid Id,
    [Range(0, 1000)] int SortOrder,
    [Required, MaxLength(50), RegularExpression("^[a-z0-9-]+$")] string Icon,
    [Required, LocalizedText(200)] Dictionary<string, string> Title,
    [Required, LocalizedText(2000)] Dictionary<string, string> Description);
