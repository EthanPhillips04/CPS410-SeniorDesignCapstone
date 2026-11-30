// Handles account creation, sign-in, and sign-out for the login page.
using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SportsAnalytics.Web.Data;
using SportsAnalytics.Web.Models;

namespace SportsAnalytics.Web.Services;

public static class AccountEndpoints
{
    public static void MapAccountEndpoints(this WebApplication app)
    {
        // Anonymous visitors can submit credentials only through the login page.
        app.MapPost("/account/sign-in", (HttpContext context, IAntiforgery antiforgery,
            IDbContextFactory<SportsDbContext> dbFactory, IPasswordHasher<AppUser> hasher) =>
            SubmitCredentialsAsync(context, antiforgery, dbFactory, hasher, register: false))
            .AllowAnonymous().RequireRateLimiting("account-attempts");
        app.MapPost("/account/register", (HttpContext context, IAntiforgery antiforgery,
            IDbContextFactory<SportsDbContext> dbFactory, IPasswordHasher<AppUser> hasher) =>
            SubmitCredentialsAsync(context, antiforgery, dbFactory, hasher, register: true))
            .AllowAnonymous().RequireRateLimiting("account-attempts");
        app.MapPost("/account/sign-out", SignOutAsync).RequireAuthorization();
    }

    private static async Task<IResult> SubmitCredentialsAsync(HttpContext context, IAntiforgery antiforgery,
        IDbContextFactory<SportsDbContext> dbFactory, IPasswordHasher<AppUser> hasher, bool register)
    {
        if (!await antiforgery.IsRequestValidAsync(context))
            return Results.Redirect("/login?error=form");

        if (context.User.Identity?.IsAuthenticated == true)
            return Results.Redirect("/");

        // Validate credentials before querying the account store or hashing a password.
        var cancellationToken = context.RequestAborted;
        var form = await context.Request.ReadFormAsync(cancellationToken);
        var userName = form["username"].ToString().Trim();
        var password = form["password"].ToString();
        if (userName.Length is < 3 or > 40 ||
            userName.Any(character => !char.IsAsciiLetterOrDigit(character) && character is not ('_' or '-')) ||
            password.Length is < 12 or > 128)
        {
            return Results.Redirect(register ? "/login?error=requirements" : "/login?error=credentials");
        }

        var normalizedName = userName.ToUpperInvariant();
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var user = await db.Users.SingleOrDefaultAsync(account => account.NormalizedUserName == normalizedName,
            cancellationToken);

        // Create the account or verify the existing account's password hash.
        if (register)
        {
            if (user is not null)
                return Results.Redirect("/login?error=unavailable");

            user = new AppUser { Id = Guid.NewGuid(), UserName = userName, NormalizedUserName = normalizedName };
            user.PasswordHash = hasher.HashPassword(user, password);
            db.Users.Add(user);
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "IX_Users_NormalizedUserName" })
            {
                return Results.Redirect("/login?error=unavailable");
            }
        }
        else
        {
            if (user is null)
                return Results.Redirect("/login?error=credentials");

            var result = hasher.VerifyHashedPassword(user, user.PasswordHash, password);
            if (result == PasswordVerificationResult.Failed)
                return Results.Redirect("/login?error=credentials");

            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash = hasher.HashPassword(user, password);
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        // Issue a cookie carrying the server-side account identifier.
        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Name, user.UserName)],
            CookieAuthenticationDefaults.AuthenticationScheme);
        await context.SignInAsync(new ClaimsPrincipal(identity));
        return Results.Redirect("/");
    }

    private static async Task<IResult> SignOutAsync(HttpContext context, IAntiforgery antiforgery)
    {
        if (!await antiforgery.IsRequestValidAsync(context))
            return Results.BadRequest();

        await context.SignOutAsync();
        return Results.Redirect("/login");
    }
}
