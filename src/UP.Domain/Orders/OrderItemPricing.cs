using UP.Domain.Products;

namespace UP.Domain.Orders;

public static class OrderItemPricing
{
    public static decimal TotalPrice(ProductType type, decimal unitPrice, int passengers) =>
        ProductTypeRules.PricingType(type) is PricingType.PerPerson
            ? unitPrice * passengers
            : unitPrice;
}
