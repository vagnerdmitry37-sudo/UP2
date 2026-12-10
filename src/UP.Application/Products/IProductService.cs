using UP.Domain.Products;

namespace UP.Application.Products;

public interface IProductService
{
    Task<CreateProductsResult> CreateAsync(IReadOnlyList<Product> products, CancellationToken cancellationToken);

    Task<ProductsPage> GetAllAsync(ProductsQuery query, CancellationToken cancellationToken);

    Task<IReadOnlyList<ProductDetails>> GetByIdsAsync(
        IReadOnlyList<Guid> ids,
        bool publishedOnly,
        CancellationToken cancellationToken);

    Task<UpdateProductsResult> UpdateAsync(IReadOnlyList<Product> products, CancellationToken cancellationToken);

    Task<ProductKeyFields?> GetKeyFieldsAsync(Guid id, CancellationToken cancellationToken);

    Task<ProductKeyFields?> UpdateKeyFieldsAsync(
        Guid id,
        ProductStatus status,
        CancellationToken cancellationToken);

    Task<CopyProductsResult> CopyAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken);

    Task<DeleteProductsResult> DeleteAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken);

    Task<bool> MoveAsync(Guid id, Guid targetId, CancellationToken cancellationToken);
}
