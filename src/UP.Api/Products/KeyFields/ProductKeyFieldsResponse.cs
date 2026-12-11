using UP.Domain.Products;

namespace UP.Api.Products.KeyFields;

public sealed record ProductKeyFieldsResponse(string Name, ProductStatus Status);
