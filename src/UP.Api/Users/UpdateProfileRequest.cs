using System.ComponentModel.DataAnnotations;

namespace UP.Api.Users;

public sealed record UpdateProfileRequest(
    [Required, MaxLength(100)] string FirstName,
    [Required, MaxLength(100)] string LastName);
