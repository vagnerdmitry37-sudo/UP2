using System.Security.Claims;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;

using UP.Infrastructure.Persistence;

namespace UP.Infrastructure.Auth;

internal static class ActiveUserValidator
{
    public static async Task ValidateAsync(TokenValidatedContext context)
    {
        AppDbContext dbContext = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();

        bool isActiveUser =
            Guid.TryParse(context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub), out Guid userId)
            && await dbContext.Users.AnyAsync(
                user => user.Id == userId && !user.IsDeactivated,
                context.HttpContext.RequestAborted);

        if (!isActiveUser)
        {
            context.Fail("The user no longer exists or is deactivated.");
        }
    }
}
