using System.Security.Claims;
using Ketemu.Data.Repositories;
using Ketemu.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;

namespace Ketemu.Services;

/// <summary>Registration, login and password rules. Passwords are hashed with PBKDF2 (ASP.NET PasswordHasher).</summary>
public class AccountService
{
    private readonly UserRepository _users;
    private readonly IPasswordHasher<User> _hasher;

    public AccountService(UserRepository users, IPasswordHasher<User> hasher)
    {
        _users = users;
        _hasher = hasher;
    }

    public string Hash(User u, string password) => _hasher.HashPassword(u, password);

    public bool Verify(User u, string password)
    {
        if (string.IsNullOrEmpty(password) || u.PasswordHash == "PENDING")
        {
            return false;
        }
        try
        {
            return _hasher.VerifyHashedPassword(u, u.PasswordHash, password) != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    /// <summary>Returns the user when the email and password match, otherwise null.</summary>
    public async Task<User?> CheckLoginAsync(string email, string password)
    {
        var u = await _users.FindByEmailAsync(email.Trim());
        return u != null && Verify(u, password) ? u : null;
    }

    public static ClaimsPrincipal ToPrincipal(User u)
    {
        var claims = new List<System.Security.Claims.Claim>
        {
            new(ClaimTypes.NameIdentifier, u.Id.ToString()),
            new(ClaimTypes.Name, u.FirstName),
            new(ClaimTypes.Role, u.Role),
            new("stamp", u.Stamp),
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    }

    public static Task SignInAsync(HttpContext http, User u) =>
        http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, ToPrincipal(u),
            new AuthenticationProperties { IsPersistent = false });

    /// <summary>
    /// Runs on every request with a login cookie. Logs the user out if the account was deleted
    /// or the password was changed elsewhere, and refreshes the name and role if they changed.
    /// </summary>
    public static async Task ValidateCookieAsync(CookieValidatePrincipalContext ctx)
    {
        var repo = ctx.HttpContext.RequestServices.GetRequiredService<UserRepository>();
        var id = ctx.Principal?.UserId() ?? 0;
        var u = id > 0 ? await repo.FindByIdAsync(id) : null;
        if (u == null || ctx.Principal!.FindFirstValue("stamp") != u.Stamp)
        {
            ctx.RejectPrincipal();
            await ctx.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return;
        }
        if (ctx.Principal!.Identity?.Name != u.FirstName || !ctx.Principal.IsInRole(u.Role))
        {
            ctx.ReplacePrincipal(ToPrincipal(u));
            ctx.ShouldRenew = true;
        }
    }
}

public static class PrincipalExtensions
{
    public static int UserId(this ClaimsPrincipal p) =>
        int.TryParse(p.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    public static bool IsAdmin(this ClaimsPrincipal p) => p.IsInRole("admin");
}
