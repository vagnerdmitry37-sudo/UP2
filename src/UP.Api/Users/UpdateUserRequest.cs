using System.ComponentModel.DataAnnotations;

namespace UP.Api.Users;

public sealed record UpdateUserRequest(
    [Required, MaxLength(100)] string FirstName,
    [Required, MaxLength(100)] string LastName,
    [Required, EmailAddress, MaxLength(256)] string Email);
