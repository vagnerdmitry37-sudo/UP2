namespace UP.Domain.Products;

public sealed class IndividualTransfer() : Product(ProductType.IndividualTransfer)
{
    public Dictionary<string, string> From { get; set; } = [];

    public Dictionary<string, string> To { get; set; } = [];

    public override IEnumerable<Dictionary<string, string>> RequiredTexts() => [.. base.RequiredTexts(), From, To];
}
