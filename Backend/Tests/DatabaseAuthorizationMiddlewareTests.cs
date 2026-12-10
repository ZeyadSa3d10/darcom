using System.Security.Claims;
using API.Security;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Tests;

public sealed class DatabaseAuthorizationMiddlewareTests
{
    private static DarcomDbContext CreateDb(string name)
    {
        var options = new DbContextOptionsBuilder<DarcomDbContext>()
            .UseInMemoryDatabase(name)
            .Options;
        return new DarcomDbContext(options);
    }

    private static DefaultHttpContext AuthenticatedContext(int userId)
    {
        var context = new DefaultHttpContext();
        context.User = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Role, "Admin"),
            new Claim("RoleId", "1")
        ], "Bearer"));
        return context;
    }

    [Fact]
    public async Task Invoke_ReplacesTokenRolesWithCurrentDatabaseRoles()
    {
        await using var db = CreateDb(nameof(Invoke_ReplacesTokenRolesWithCurrentDatabaseRoles));
        db.Users.Add(new User { Id = 41, UserName = "user41", Email = "user41@test.local", IsActive = true });
        db.Roles.Add(new Role { Id = 7, Name = "Buyer", NormalizedName = "BUYER" });
        db.UserRoles.Add(new IdentityUserRole<int> { UserId = 41, RoleId = 7 });
        await db.SaveChangesAsync();

        var nextCalled = false;
        var middleware = new DatabaseAuthorizationMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });
        var context = AuthenticatedContext(41);

        await middleware.InvokeAsync(context, db);

        Assert.True(nextCalled);
        Assert.True(context.User.IsInRole("Buyer"));
        Assert.False(context.User.IsInRole("Admin"));
        Assert.Equal("7", context.User.FindFirst("RoleId")?.Value);
    }

    [Fact]
    public async Task Invoke_RejectsDeletedOrDisabledUsersBeforeEndpoint()
    {
        await using var db = CreateDb(nameof(Invoke_RejectsDeletedOrDisabledUsersBeforeEndpoint));
        db.Users.Add(new User { Id = 42, UserName = "user42", Email = "user42@test.local", IsActive = false });
        await db.SaveChangesAsync();

        var nextCalled = false;
        var middleware = new DatabaseAuthorizationMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });
        var context = AuthenticatedContext(42);

        await middleware.InvokeAsync(context, db);

        Assert.False(nextCalled);
        Assert.Equal(StatusCodes.Status401Unauthorized, context.Response.StatusCode);

        context = AuthenticatedContext(404); // A validly signed token for a user deleted after login.
        await middleware.InvokeAsync(context, db);
        Assert.Equal(StatusCodes.Status401Unauthorized, context.Response.StatusCode);
    }

    [Fact]
    public async Task Invoke_ReflectsRoleAdditionAndRemovalWithoutWaitingForTokenExpiration()
    {
        await using var db = CreateDb(nameof(Invoke_ReflectsRoleAdditionAndRemovalWithoutWaitingForTokenExpiration));
        db.Users.Add(new User { Id = 43, UserName = "user43", Email = "user43@test.local", IsActive = true });
        db.Roles.Add(new Role { Id = 1, Name = "Admin", NormalizedName = "ADMIN" });
        await db.SaveChangesAsync();

        var middleware = new DatabaseAuthorizationMiddleware(_ => Task.CompletedTask);
        var context = AuthenticatedContext(43); // Simulates an old token that still says Admin.
        await middleware.InvokeAsync(context, db);
        Assert.False(context.User.IsInRole("Admin"));

        db.UserRoles.Add(new IdentityUserRole<int> { UserId = 43, RoleId = 1 });
        await db.SaveChangesAsync();
        context = AuthenticatedContext(43);
        await middleware.InvokeAsync(context, db);
        Assert.True(context.User.IsInRole("Admin"));

        db.UserRoles.Remove(await db.UserRoles.SingleAsync());
        await db.SaveChangesAsync();
        context = AuthenticatedContext(43);
        await middleware.InvokeAsync(context, db);
        Assert.False(context.User.IsInRole("Admin"));
    }
}
