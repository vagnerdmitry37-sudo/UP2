namespace UP.Domain.Products;

public static class ProductTypeRules
{
    public static PricingType PricingType(ProductType type) => type switch
    {
        ProductType.GroupExcursion or ProductType.GroupTransfer => Products.PricingType.PerPerson,
        ProductType.IndividualExcursion => Products.PricingType.PerGroup,
        ProductType.IndividualTransfer => Products.PricingType.PerVehicle,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
    };

    public static int? MaxMeetingPoints(ProductType type) => type switch
    {
        ProductType.GroupExcursion or ProductType.GroupTransfer => null,
        ProductType.IndividualExcursion or ProductType.IndividualTransfer => 1,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
    };
}
