using System.Text.RegularExpressions;
using Ketemu.Data.Repositories;
using Ketemu.Helpers;
using Ketemu.Models.ViewModels;
using Ketemu.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ketemu.Controllers;

/// <summary>Notification list: open, mark read, mark all read, delete one, clear all (R23).</summary>
[Authorize]
public class NotificationsController : Controller
{
    private const int PerPage = 20;

    private readonly NotificationRepository _notes;

    public NotificationsController(NotificationRepository notes)
    {
        _notes = notes;
    }

    [HttpGet("/notifications")]
    public async Task<IActionResult> Index(int? page)
    {
        var me = User.UserId();
        var paging = new Paging(page, PerPage, await _notes.CountByUserAsync(me));
        return View(new NotificationsViewModel
        {
            Notes = await _notes.ListByUserAsync(me, paging.Size, paging.Offset),
            Paging = paging,
            Unread = await _notes.CountUnreadAsync(me),
        });
    }

    /// <summary>Marks one as read. With go=/items/{id} it then opens that item.</summary>
    [HttpPost("/notifications/{id:int}/read")]
    public async Task<IActionResult> Read(int id, string? go)
    {
        if (!await _notes.MarkReadAsync(id, User.UserId())) return NotFound();
        if (go != null && Regex.IsMatch(go, @"^/items/\d+$")) return Redirect(go);
        TempData.Ok("Marked as read.");
        return Redirect("/notifications");
    }

    [HttpPost("/notifications/{id:int}/delete")]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _notes.DeleteAsync(id, User.UserId())) return NotFound();
        TempData.Ok("Notification deleted.");
        return Redirect("/notifications");
    }

    [HttpPost("/notifications/read-all")]
    public async Task<IActionResult> ReadAll()
    {
        await _notes.MarkAllReadAsync(User.UserId());
        TempData.Ok("Marked all as read.");
        return Redirect("/notifications");
    }

    [HttpPost("/notifications/clear")]
    public async Task<IActionResult> Clear()
    {
        await _notes.ClearAsync(User.UserId());
        TempData.Ok("Notifications cleared.");
        return Redirect("/notifications");
    }
}
