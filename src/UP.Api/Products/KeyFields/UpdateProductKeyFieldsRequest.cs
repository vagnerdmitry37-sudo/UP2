using System.ComponentModel.DataAnnotations;

using UP.Domain.Products;

namespace UP.Api.Products.KeyFields;

public sealed record UpdateProductKeyFieldsRequest(
    [EnumDataType(typeof(ProductStatus))] ProductStatus Status);
