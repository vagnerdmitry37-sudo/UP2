using UP.Api.ReferenceData;
using UP.Domain.Orders;
using UP.Domain.Products;
using UP.Domain.Settings;

namespace UP.UnitTests.ReferenceData;

public sealed class ReferenceDataLabelsTests
{
    [Fact]
    public void Every_product_type_has_a_label() =>
        Enum.GetValues<ProductType>().ShouldAllBe(value => !string.IsNullOrWhiteSpace(value.Label()));

    [Fact]
    public void Every_product_status_has_a_label() =>
        Enum.GetValues<ProductStatus>().ShouldAllBe(value => !string.IsNullOrWhiteSpace(value.Label()));

    [Fact]
    public void Every_pricing_type_has_a_label() =>
        Enum.GetValues<PricingType>().ShouldAllBe(value => !string.IsNullOrWhiteSpace(value.Label()));

    [Fact]
    public void Every_order_status_has_a_label() =>
        Enum.GetValues<OrderStatus>().ShouldAllBe(value => !string.IsNullOrWhiteSpace(value.Label()));

    [Fact]
    public void Every_theme_has_a_label() =>
        Enum.GetValues<Theme>().ShouldAllBe(value => !string.IsNullOrWhiteSpace(value.Label()));
}
