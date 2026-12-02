using UP.Domain.Products;

namespace UP.UnitTests.Products;

public sealed class ProductTypeRulesTests
{
    [Theory]
    [InlineData(ProductType.GroupExcursion, PricingType.PerPerson)]
    [InlineData(ProductType.GroupTransfer, PricingType.PerPerson)]
    [InlineData(ProductType.IndividualExcursion, PricingType.PerGroup)]
    [InlineData(ProductType.IndividualTransfer, PricingType.PerVehicle)]
    public void Product_type_decides_how_it_is_priced(ProductType type, PricingType expected) =>
        ProductTypeRules.PricingType(type).ShouldBe(expected);

    [Fact]
    public void Every_product_type_has_a_pricing_type() =>
        Enum.GetValues<ProductType>().ShouldAllBe(type => Enum.IsDefined(ProductTypeRules.PricingType(type)));
}
