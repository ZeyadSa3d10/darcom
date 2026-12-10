using System.Security.Claims;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace API.Security;

/// <summary>Refreshes user activity and role claims from Identity tables for every authenticated request.</summary>
public sealed class DatabaseAuthorizationMiddleware
{
    private readonly RequestDelegate _next;

    public DatabaseAuthorizationMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, DarcomDbContext db)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var idValue = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? context.User.FindFirstValue("sub");
            if (!int.TryParse(idValue, out var userId))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }

            var isActive = await db.Users.AsNoTracking()
                .Where(user => user.Id == userId)
                .Select(user => (bool?)user.IsActive)
                .SingleOrDefaultAsync(context.RequestAborted);
            if (isActive != true)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }

            var currentRoles = await (from userRole in db.UserRoles.AsNoTracking()
                                      join role in db.Roles.AsNoTracking() on userRole.RoleId equals role.Id
                                      where userRole.UserId == userId
                                      select new { role.Id, role.Name })
                .ToListAsync(context.RequestAborted);

            if (context.User.Identity is ClaimsIdentity identity)
            {
                foreach (var claim in identity.FindAll(ClaimTypes.Role).ToArray())
                    identity.RemoveClaim(claim);
                foreach (var claim in identity.FindAll("RoleId").ToArray())
                    identity.RemoveClaim(claim);
                foreach (var role in currentRoles)
                {
                    if (!string.IsNullOrWhiteSpace(role.Name))
                        identity.AddClaim(new Claim(ClaimTypes.Role, role.Name));
                    identity.AddClaim(new Claim("RoleId", role.Id.ToString()));
                }
            }
        }

        await _next(context);
    }
}
