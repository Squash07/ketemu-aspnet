using Ketemu.Data.Repositories;
using Ketemu.Models;
using Ketemu.Models.ViewModels;
using Ketemu.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace Ketemu.Controllers;

/// <summary>Registration, login and logout (R1–R3).</summary>
public class AccountController : Controller
{
    private readonly UserRepository _users;
    private readonly AccountService _accounts;

    public AccountController(UserRepository users, AccountService accounts)
    {
        _users = users;
        _accounts = accounts;
    }

    [HttpGet("/register")]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true) return Redirect("/");
        return View(new RegisterViewModel());
    }

    [HttpPost("/register")]
    public async Task<IActionResult> Register(RegisterViewModel vm)
    {
        if (User.Identity?.IsAuthenticated == true) return Redirect("/");
        vm.Nrp = vm.Nrp?.Trim();
        vm.FullName = vm.FullName?.Trim();
        vm.Email = vm.Email?.Trim().ToLowerInvariant();
        vm.Phone = string.IsNullOrWhiteSpace(vm.Phone) ? null : vm.Phone.Trim();

        if (ModelState.IsValid && await _users.NrpTakenAsync(vm.Nrp!))
            ModelState.AddModelError(nameof(vm.Nrp), "NRP is already registered. Log in instead.");
        if (ModelState.IsValid && await _users.EmailTakenAsync(vm.Email!))
            ModelState.AddModelError(nameof(vm.Email), "Email is already registered. Log in instead.");
        if (!ModelState.IsValid) return View(vm);

        var u = new User { Nrp = vm.Nrp!, FullName = vm.FullName!, Email = vm.Email!, Phone = vm.Phone };
        u.PasswordHash = _accounts.Hash(u, vm.Password!);
        u.Id = await _users.CreateAsync(u);
        await AccountService.SignInAsync(HttpContext, (await _users.FindByIdAsync(u.Id))!);
        TempData.Ok("Account created. You can report an item or file a claim now.");
        return Redirect("/");
    }

    [HttpGet("/login")]
    public IActionResult Login(string? next)
    {
        if (User.Identity?.IsAuthenticated == true) return Redirect("/");
        return View(new LoginViewModel { Next = next });
    }

    [HttpPost("/login")]
    public async Task<IActionResult> Login(LoginViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);
        var u = await _accounts.CheckLoginAsync(vm.Email!, vm.Password!);
        if (u == null)
        {
            // One general message, so the form does not reveal which emails are registered.
            ModelState.AddModelError(nameof(vm.Password), "Email or password is wrong.");
            return View(vm);
        }
        await AccountService.SignInAsync(HttpContext, u);
        TempData.Ok($"Logged in. Welcome back, {u.FirstName}.");
        return Url.IsLocalUrl(vm.Next) ? Redirect(vm.Next!) : Redirect("/");
    }

    [HttpPost("/logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData.Ok("Logged out.");
        return Redirect("/");
    }
}
