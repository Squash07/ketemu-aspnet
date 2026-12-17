using Ketemu.Data.Repositories;
using Ketemu.Models;
using Ketemu.Models.ViewModels;
using Ketemu.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ketemu.Controllers;

/// <summary>Profile: view, edit, change password, delete the account (R4–R5).</summary>
[Authorize]
[Route("profile")]
public class ProfileController : Controller
{
    private readonly UserRepository _users;
    private readonly AccountService _accounts;

    public ProfileController(UserRepository users, AccountService accounts)
    {
        _users = users;
        _accounts = accounts;
    }

    private async Task<User> MeAsync() => (await _users.FindByIdAsync(User.UserId()))!;

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var me = await MeAsync();
        var (posted, returned) = await _users.StatsAsync(me.Id);
        return View(new ProfileViewModel { User = me, Posted = posted, Returned = returned });
    }

    [HttpGet("edit")]
    public async Task<IActionResult> Edit()
    {
        var me = await MeAsync();
        return View(new ProfileEditViewModel { Nrp = me.Nrp, FullName = me.FullName, Email = me.Email, Phone = me.Phone });
    }

    [HttpPost("edit")]
    public async Task<IActionResult> Edit(ProfileEditViewModel vm)
    {
        var me = await MeAsync();
        vm.Nrp = vm.Nrp?.Trim();
        vm.FullName = vm.FullName?.Trim();
        vm.Email = vm.Email?.Trim().ToLowerInvariant();
        vm.Phone = string.IsNullOrWhiteSpace(vm.Phone) ? null : vm.Phone.Trim();

        if (ModelState.IsValid && await _users.NrpTakenAsync(vm.Nrp!, me.Id))
            ModelState.AddModelError(nameof(vm.Nrp), "Another account already uses this NRP.");
        if (ModelState.IsValid && await _users.EmailTakenAsync(vm.Email!, me.Id))
            ModelState.AddModelError(nameof(vm.Email), "Email is already registered to another account.");
        if (!ModelState.IsValid) return View(vm);

        me.Nrp = vm.Nrp!;
        me.FullName = vm.FullName!;
        me.Email = vm.Email!;
        me.Phone = vm.Phone;
        await _users.UpdateProfileAsync(me);
        await AccountService.SignInAsync(HttpContext, me);
        TempData.Ok("Profile saved.");
        return Redirect("/profile");
    }

    [HttpGet("password")]
    public IActionResult Password() => View(new ChangePasswordViewModel());

    [HttpPost("password")]
    public async Task<IActionResult> Password(ChangePasswordViewModel vm)
    {
        var me = await MeAsync();
        if (!string.IsNullOrEmpty(vm.Current) && !_accounts.Verify(me, vm.Current))
            ModelState.AddModelError(nameof(vm.Current), "That is not your current password. Try again.");
        if (!ModelState.IsValid) return View(vm);

        me.PasswordHash = _accounts.Hash(me, vm.Password!);
        await _users.UpdatePasswordAsync(me.Id, me.PasswordHash);
        // New cookie with the new stamp; cookies issued before the change stop working.
        await AccountService.SignInAsync(HttpContext, me);
        TempData.Ok("Password changed.");
        return Redirect("/profile");
    }

    [HttpGet("delete")]
    public IActionResult Delete() => View(new DeleteAccountViewModel());

    [HttpPost("delete")]
    public async Task<IActionResult> Delete(DeleteAccountViewModel vm)
    {
        var me = await MeAsync();
        if (!string.IsNullOrEmpty(vm.Password) && !_accounts.Verify(me, vm.Password))
            ModelState.AddModelError(nameof(vm.Password), "That is not your password. Your account was not deleted.");
        if (ModelState.IsValid && me.IsAdmin && await _users.CountAdminsAsync() <= 1)
            ModelState.AddModelError(nameof(vm.Password), "You are the last desk admin. Give another account the admin role first.");
        if (!ModelState.IsValid) return View(vm);

        await _users.DeleteAsync(me.Id);
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData.Ok("Account deleted. Your items, claims and comments were removed with it.");
        return Redirect("/");
    }
}
