using System.Security.Claims;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;

using UP.Infrastructure.Persistence;

namespace UP.Infrastructure.Auth;

internal static class UserExistsValidator
{
    public static async Task ValidateAsync(TokenValidatedContext context)
    {
        AppDbContext dbContext = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();

        bool userExists =
            Guid.TryParse(context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub), out Guid userId)
            && await dbContext.Users.AnyAsync(user => user.Id == userId, context.HttpContext.RequestAborted);

        if (!userExists)
        {
            context.Fail("The user no longer exists.");
        }
    }
}
