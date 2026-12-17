using Ketemu.Data.Repositories;
using Ketemu.Helpers;
using Ketemu.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Ketemu.Controllers;

/// <summary>Home page: hero, and the board with search, filters and paging (R7).</summary>
public class HomeController : Controller
{
    private const int PageSize = 12;
    private static readonly string[] Statuses = { "open", "claimed", "returned", "closed" };

    private readonly ItemRepository _items;
    private readonly CategoryRepository _categories;
    private readonly LocationRepository _locations;

    public HomeController(ItemRepository items, CategoryRepository categories, LocationRepository locations)
    {
        _items = items;
        _categories = categories;
        _locations = locations;
    }

    [HttpGet("/")]
    public async Task<IActionResult> Index(string? kind, int? category, int? place, string? status, string? q, int? page)
    {
        q = q?.Trim();
        var filter = new ItemFilter
        {
            Kind = kind is "lost" or "found" ? kind : null,
            CategoryId = category,
            LocationId = place,
            Status = status != null && Statuses.Contains(status) ? status : null,
            Q = string.IsNullOrEmpty(q) ? null : q.Length > 80 ? q[..80] : q,
        };
        var paging = new Paging(page, PageSize, await _items.CountAsync(filter));
        var counts = await _items.CountByKindAsync(filter);
        var today = Fmt.TodayWib;
        return View(new BoardViewModel
        {
            Filter = filter,
            Items = await _items.SearchAsync(filter, paging.Size, paging.Offset),
            Paging = paging,
            CountAll = counts.All,
            CountLost = counts.Lost,
            CountFound = counts.Found,
            ReturnedThisMonth = await _items.CountReturnedSinceAsync(new DateOnly(today.Year, today.Month, 1)),
            Categories = await _categories.ListAllAsync(),
            Locations = await _locations.ListAllAsync(),
        });
    }
}
