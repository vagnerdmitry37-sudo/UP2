using Riok.Mapperly.Abstractions;

using UP.Application.Users;

namespace UP.Api.Users;

[Mapper]
internal static partial class UserMapper
{
    public static partial UserResponse ToResponse(this UserAccount user);

    [MapperIgnoreSource(nameof(UserAccount.Id))]
    [MapperIgnoreSource(nameof(UserAccount.IsPending))]
    [MapperIgnoreSource(nameof(UserAccount.CreatedAt))]
    public static partial ProfileResponse ToProfileResponse(this UserAccount user, string? photoUrl);

    public static partial UserDetailsResponse ToDetailsResponse(this UserAccount user, string? photoUrl);

    public static partial UsersPageResponse ToResponse(this UsersPage page);
}
