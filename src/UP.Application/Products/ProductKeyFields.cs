using UP.Domain.Products;

namespace UP.Application.Products;

public sealed record ProductKeyFields(
    Dictionary<string, string> Name,
    ProductStatus Status,
    string DefaultLanguageCode);
