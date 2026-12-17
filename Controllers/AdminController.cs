using Ketemu.Data.Repositories;
using Ketemu.Helpers;
using Ketemu.Models.ViewModels;
using Ketemu.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace Ketemu.Controllers;

/// <summary>The SKK desk: ledger, categories, locations and users (R19–R22). Admins only.</summary>
[Authorize(Roles = "admin")]
public class AdminController : Controller
{
    private const int UsersPerPage = 20;

    private readonly ItemRepository _items;
    private readonly ClaimRepository _claims;
    private readonly CategoryRepository _categories;
    private readonly LocationRepository _locations;
    private readonly UserRepository _users;

    public AdminController(ItemRepository items, ClaimRepository claims, CategoryRepository categories,
        LocationRepository locations, UserRepository users)
    {
        _items = items;
        _claims = claims;
        _categories = categories;
        _locations = locations;
        _users = users;
    }

    // ---------- Desk ledger (R22) ----------

    [HttpGet("/admin")]
    public async Task<IActionResult> Ledger()
    {
        var (lost, found) = await _items.CountOpenByKindAsync();
        return View(new LedgerViewModel
        {
            ByStatus = await _items.CountByStatusAsync(),
            OpenLost = lost,
            OpenFound = found,
            PendingClaims = await _claims.CountPendingAsync(),
            Newest = await _items.NewestAsync(20),
        });
    }

    // ---------- Categories (R19) ----------

    [HttpGet("/admin/categories")]
    public async Task<IActionResult> Categories() =>
        View(new CategoriesViewModel { Categories = await _categories.ListAllAsync() });

    [HttpPost("/admin/categories")]
    public async Task<IActionResult> AddCategory([Bind(Prefix = "Form")] CategoryFormViewModel form)
    {
        await CheckCategoryAsync(form, "Form.");
        if (!ModelState.IsValid)
        {
            Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
            return View("Categories", new CategoriesViewModel { Categories = await _categories.ListAllAsync(), Form = form });
        }
        await _categories.CreateAsync(form.Name!, form.Icon!);
        TempData.Ok($"Category added. {form.Name} is now on the report form.");
        return Redirect("/admin/categories");
    }

    [HttpGet("/admin/categories/{id:int}/edit")]
    public async Task<IActionResult> EditCategory(int id)
    {
        var c = await _categories.FindByIdAsync(id);
        if (c == null) return NotFound();
        return View(new CategoryFormViewModel { Id = c.Id, Name = c.Name, Icon = c.Icon });
    }

    [HttpPost("/admin/categories/{id:int}/edit")]
    public async Task<IActionResult> EditCategory(int id, CategoryFormViewModel form)
    {
        var c = await _categories.FindByIdAsync(id);
        if (c == null) return NotFound();
        form.Id = id;
        await CheckCategoryAsync(form, "");
        if (!ModelState.IsValid)
        {
            Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
            return View(form);
        }
        await _categories.UpdateAsync(id, form.Name!, form.Icon!);
        TempData.Ok("Category saved.");
        return Redirect("/admin/categories");
    }

    [HttpPost("/admin/categories/{id:int}/delete")]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        var c = await _categories.FindByIdAsync(id);
        if (c == null) return NotFound();
        if (c.ItemCount > 0 || !await TryDeleteAsync(() => _categories.DeleteAsync(id)))
        {
            var n = Math.Max(c.ItemCount, 1);
            TempData.Error($"{(n == 1 ? "1 item uses" : $"{n} items use")} {c.Name}. Move {(n == 1 ? "it" : "them")} to another category first.");
        }
        else
        {
            TempData.Ok($"Category deleted. {c.Name} is no longer on the report form.");
        }
        return Redirect("/admin/categories");
    }

    private async Task CheckCategoryAsync(CategoryFormViewModel form, string prefix)
    {
        form.Name = form.Name?.Trim();
        if (!Icons.IsValid(form.Icon)) ModelState.AddModelError(prefix + "Icon", "Pick one of the icons.");
        if (!string.IsNullOrEmpty(form.Name) && await _categories.NameTakenAsync(form.Name, form.Id))
            ModelState.AddModelError(prefix + "Name", "Name already exists. Pick another name.");
    }

    // ---------- Locations (R20) ----------

    [HttpGet("/admin/locations")]
    public async Task<IActionResult> Locations() =>
        View(new LocationsViewModel { Locations = await _locations.ListForAdminAsync() });

    [HttpPost("/admin/locations")]
    public async Task<IActionResult> AddLocation([Bind(Prefix = "Form")] LocationFormViewModel form)
    {
        await CheckLocationAsync(form, "Form.");
        if (!ModelState.IsValid)
        {
            Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
            return View("Locations", new LocationsViewModel { Locations = await _locations.ListForAdminAsync(), Form = form });
        }
        await _locations.CreateAsync(form.Name!, form.Zone, form.SkkPost);
        TempData.Ok(form.SkkPost ? $"Location added. {form.Name} is also a pickup point for claims." : "Location added.");
        return Redirect("/admin/locations");
    }

    [HttpGet("/admin/locations/{id:int}/edit")]
    public async Task<IActionResult> EditLocation(int id)
    {
        var l = await _locations.FindByIdAsync(id);
        if (l == null) return NotFound();
        return View(new LocationFormViewModel { Id = l.Id, Name = l.Name, Zone = l.Zone, SkkPost = l.IsSkkPost });
    }

    [HttpPost("/admin/locations/{id:int}/edit")]
    public async Task<IActionResult> EditLocation(int id, LocationFormViewModel form)
    {
        var l = await _locations.FindByIdAsync(id);
        if (l == null) return NotFound();
        form.Id = id;
        await CheckLocationAsync(form, "");
        if (!ModelState.IsValid)
        {
            Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
            return View(form);
        }
        await _locations.UpdateAsync(id, form.Name!, form.Zone, form.SkkPost);
        TempData.Ok("Location saved.");
        return Redirect("/admin/locations");
    }

    [HttpPost("/admin/locations/{id:int}/delete")]
    public async Task<IActionResult> DeleteLocation(int id)
    {
        var l = await _locations.FindByIdAsync(id);
        if (l == null) return NotFound();
        var held = await _locations.CountHeldItemsAsync(id);
        if (l.ItemCount > 0 || !await TryDeleteAsync(() => _locations.DeleteAsync(id)))
        {
            var n = Math.Max(l.ItemCount, 1);
            TempData.Error($"{(n == 1 ? "1 item was" : $"{n} items were")} reported at {l.Name}. Move {(n == 1 ? "it" : "them")} to another location first.");
        }
        else
        {
            TempData.Ok("Location deleted." + (held > 0 ? " Items it was holding now show no post." : ""));
        }
        return Redirect("/admin/locations");
    }

    private async Task CheckLocationAsync(LocationFormViewModel form, string prefix)
    {
        form.Name = form.Name?.Trim();
        form.Zone = string.IsNullOrWhiteSpace(form.Zone) ? null : form.Zone.Trim();
        if (!string.IsNullOrEmpty(form.Name) && await _locations.NameTakenAsync(form.Name, form.Id))
            ModelState.AddModelError(prefix + "Name", "Name already exists. Pick another name.");
    }

    // ---------- Users (R21) ----------

    [HttpGet("/admin/users")]
    public async Task<IActionResult> Users(string? q, int? page)
    {
        q = q?.Trim() ?? "";
        if (q.Length > 80) q = q[..80];
        var paging = new Paging(page, UsersPerPage, await _users.CountSearchAsync(q));
        return View(new UsersViewModel
        {
            Users = await _users.SearchAsync(q, paging.Size, paging.Offset),
            Paging = paging,
            Q = q,
            MeId = User.UserId(),
        });
    }

    [HttpPost("/admin/users/{id:int}/role")]
    public async Task<IActionResult> ChangeRole(int id, string? role)
    {
        var target = await _users.FindByIdAsync(id);
        if (target == null) return NotFound();
        if (role != "admin" && role != "student")
            TempData.Error("Pick student or admin.");
        else if (id == User.UserId())
            TempData.Error("You cannot change your own role. Ask another admin to do it.");
        else
        {
            await _users.UpdateRoleAsync(id, role);
            TempData.Ok($"Role changed. {target.FullName} is now {(role == "admin" ? "a desk admin." : "a student.")}");
        }
        return Redirect(BackToUsers());
    }

    [HttpPost("/admin/users/{id:int}/delete")]
    public async Task<IActionResult> DeleteUser(int id)
    {
        var target = await _users.FindByIdAsync(id);
        if (target == null) return NotFound();
        if (id == User.UserId())
        {
            TempData.Error("You cannot remove your own account here. Use Delete my account on your profile.");
        }
        else
        {
            await _users.DeleteAsync(id);
            TempData.Ok($"Account removed. {target.FullName}'s items, claims and comments went with it.");
        }
        return Redirect(BackToUsers());
    }

    /// <summary>Back to the same search and page after a change, when the form came from there.</summary>
    private string BackToUsers()
    {
        var referer = Request.Headers.Referer.ToString();
        if (Uri.TryCreate(referer, UriKind.Absolute, out var u) && u.Host == Request.Host.Host && u.AbsolutePath == "/admin/users")
            return "/admin/users" + u.Query;
        return "/admin/users";
    }

    /// <summary>Runs a delete and returns false when a foreign key still points at the row.</summary>
    private static async Task<bool> TryDeleteAsync(Func<Task> delete)
    {
        try
        {
            await delete();
            return true;
        }
        catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            return false;
        }
    }
}
