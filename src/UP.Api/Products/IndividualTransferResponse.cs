namespace UP.Api.Products;

public sealed record IndividualTransferResponse(Dictionary<string, string> From, Dictionary<string, string> To);
