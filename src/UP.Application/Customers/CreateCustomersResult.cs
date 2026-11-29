using UP.Domain.Customers;

namespace UP.Application.Customers;

public sealed record CreateCustomersResult(IReadOnlyList<Customer> Created, IReadOnlyList<string> TakenEmails);
