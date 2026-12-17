using Ketemu.Data.Repositories;
using Ketemu.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ketemu.Controllers;

/// <summary>Saved items with a private note (R18). Watchers get a notification when a saved item changes.</summary>
[Authorize]
public class WatchlistController : Controller
{
    public const int NoteMax = 140;

    private readonly WatchlistRepository _watchlist;
    private readonly ItemRepository _items;

    public WatchlistController(WatchlistRepository watchlist, ItemRepository items)
    {
        _watchlist = watchlist;
        _items = items;
    }

    [HttpGet("/watchlist")]
    public async Task<IActionResult> Index() => View(await _watchlist.ListByUserAsync(User.UserId()));

    [HttpPost("/watchlist/add")]
    public async Task<IActionResult> Add(int itemId)
    {
        var item = await _items.FindByIdAsync(itemId);
        if (item == null) return NotFound();
        await _watchlist.AddAsync(User.UserId(), item.Id);
        TempData.Ok($"Saved to watchlist. We'll tell you when {item.Code} changes.");
        return Redirect($"/items/{item.Id}");
    }

    [HttpPost("/watchlist/note")]
    public async Task<IActionResult> Note(int itemId, string? note)
    {
        note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (note != null && note.Length > NoteMax)
            TempData.Error($"Keep the note under {NoteMax} characters. It was not saved.");
        else if (!await _watchlist.UpdateNoteAsync(User.UserId(), itemId, note))
            TempData.Error("That item is not in your watchlist any more.");
        else
            TempData.Ok(note == null ? "Note cleared." : "Note saved.");
        return Redirect($"/watchlist#w-{itemId}");
    }

    [HttpPost("/watchlist/remove")]
    public async Task<IActionResult> Remove(int itemId, string? back)
    {
        await _watchlist.RemoveAsync(User.UserId(), itemId);
        TempData.Ok("Removed from watchlist.");
        return Redirect(!string.IsNullOrEmpty(back) && Url.IsLocalUrl(back) ? back : "/watchlist");
    }
}
