using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SalongZodiak.Data;

namespace SalongZodiak.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/login", async (
            HttpContext httpContext,
            AppDbContext db,
            IPasswordHasher<AdminUser> hasher) =>
        {
            var form = await httpContext.Request.ReadFormAsync();
            var email = form["email"].ToString().Trim().ToLowerInvariant();
            var password = form["password"].ToString();
            var returnUrl = form["returnUrl"].ToString();

            var user = await db.AdminUsers.FirstOrDefaultAsync(u => u.Email == email && u.IsActive);
            if (user is null)
            {
                return Results.Redirect("/admin/login?error=1");
            }

            var verification = hasher.VerifyHashedPassword(user, user.PasswordHash, password);
            if (verification == PasswordVerificationResult.Failed)
            {
                return Results.Redirect("/admin/login?error=1");
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.Name, user.DisplayName),
                new(ClaimTypes.Role, "Admin")
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await httpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7) });

            var target = !string.IsNullOrWhiteSpace(returnUrl) && returnUrl.StartsWith("/admin", StringComparison.OrdinalIgnoreCase)
                ? returnUrl
                : "/admin";

            return Results.Redirect(target);
        }).DisableAntiforgery();

        app.MapPost("/api/auth/logout", async (HttpContext httpContext) =>
        {
            await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.Redirect("/");
        }).DisableAntiforgery();

        return app;
    }
}
