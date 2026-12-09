using UP.Domain.Products;

namespace UP.Application.Products;

public sealed record CopyProductsResult(IReadOnlyList<Product> Created, IReadOnlyList<Guid> MissingIds);
