using UP.Domain.Products;

namespace UP.Api.Products;

public sealed record ProductKeyFieldsResponse(string Name, ProductStatus Status);
