using System.ComponentModel.DataAnnotations;

using UP.Api.Translations;

namespace UP.Api.Products;

public sealed record IndividualTransferRequest(
    [Required, LocalizedText(200)] Dictionary<string, string> From,
    [Required, LocalizedText(200)] Dictionary<string, string> To);
