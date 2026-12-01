using System.ComponentModel.DataAnnotations;

namespace UP.Api.Products;

public sealed record IndividualTransferRequest(
    [Required, LocalizedText(200)] Dictionary<string, string> From,
    [Required, LocalizedText(200)] Dictionary<string, string> To);
