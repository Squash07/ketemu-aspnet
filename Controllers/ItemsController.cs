using Ketemu.Data.Repositories;
using Ketemu.Helpers;
using Ketemu.Models;
using Ketemu.Models.ViewModels;
using Ketemu.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ketemu.Controllers;

/// <summary>Item reports: report, item page, edit, delete, close, reopen, mark recovered (R6–R9).</summary>
[Route("items")]
public class ItemsController : Controller
{
    private readonly ItemRepository _items;
    private readonly CategoryRepository _categories;
    private readonly LocationRepository _locations;
    private readonly UserRepository _users;
    private readonly ItemService _service;
    private readonly PhotoRepository _photos;

    /// <summary>Room for 3 photos of 1 MB plus the form, and for a too-large file so it gets a clear error.</summary>
    private const long UploadLimit = 16 * 1024 * 1024;

    public ItemsController(ItemRepository items, CategoryRepository categories, LocationRepository locations,
        UserRepository users, ItemService service, PhotoRepository photos)
    {
        _photos = photos;
        _items = items;
        _categories = categories;
        _locations = locations;
        _users = users;
        _service = service;
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Detail(int id, int? photo, [FromServices] ItemPageBuilder page)
    {
        var item = await _items.FindByIdAsync(id);
        if (item == null) return NotFound();
        return View(await page.BuildAsync(item, User, photo, pressStamp: TempData["stamp"] is true));
    }

    [Authorize]
    [HttpGet("new")]
    public async Task<IActionResult> New(string? kind, string? title)
    {
        var vm = new ItemFormViewModel
        {
            Kind = kind == "found" ? "found" : "lost",
            Title = title?.Trim(),
            EventDate = Fmt.TodayWib,
        };
        return await FormView(vm);
    }

    [Authorize]
    [HttpPost("new")]
    [RequestSizeLimit(UploadLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = UploadLimit)]
    public async Task<IActionResult> New(ItemFormViewModel vm)
    {
        var uploads = await PhotoUploads.ReadAsync(vm.Photos, 0, ModelState, nameof(vm.Photos));
        var item = await ValidateAsync(vm);
        if (item == null) return await FormView(vm);

        item.ReporterId = User.UserId();
        item.Kind = vm.Kind!;
        var id = await _service.CreateAsync(item, uploads);
        var created = await _items.FindByIdAsync(id);
        TempData.Ok($"Item reported. Its tag number is {created!.Code}." + (uploads.Count > 0 ? $" {Ketemu.Helpers.Fmt.Plural(uploads.Count, "photo")} added." : ""));
        TempData["stamp"] = true;
        return Redirect($"/items/{id}");
    }

    [Authorize]
    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await _items.FindByIdAsync(id);
        if (item == null) return NotFound();
        ItemService.RequireManage(item, User);
        return await FormView(new ItemFormViewModel
        {
            Id = item.Id,
            Code = item.Code,
            Kind = item.Kind,
            Status = item.Status,
            Title = item.Title,
            CategoryId = item.CategoryId,
            LocationId = item.LocationId,
            LocationDetail = item.LocationDetail,
            EventDate = item.EventDate,
            HeldAtId = item.HeldAtId,
            Description = item.Description,
        });
    }

    [Authorize]
    [HttpPost("{id:int}/edit")]
    [RequestSizeLimit(UploadLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = UploadLimit)]
    public async Task<IActionResult> Edit(int id, ItemFormViewModel vm)
    {
        var current = await _items.FindByIdAsync(id);
        if (current == null) return NotFound();
        ItemService.RequireManage(current, User);

        // Kind cannot change after posting.
        vm.Id = current.Id;
        vm.Code = current.Code;
        vm.Kind = current.Kind;
        vm.Status = current.Status;
        ModelState.Remove(nameof(vm.Kind));
        var uploads = await PhotoUploads.ReadAsync(vm.Photos, await _photos.CountByItemAsync(id), ModelState, nameof(vm.Photos));
        var changed = await ValidateAsync(vm);
        if (changed == null) return await FormView(vm);

        changed.Kind = current.Kind;
        await _service.UpdateAsync(current, changed, uploads, User);
        TempData.Ok(uploads.Count > 0 ? $"Changes saved. {Ketemu.Helpers.Fmt.Plural(uploads.Count, "photo")} added." : "Changes saved.");
        return Redirect($"/items/{id}");
    }

    [Authorize]
    [HttpPost("{id:int}/delete")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await _items.FindByIdAsync(id);
        if (item == null) return NotFound();
        await _service.DeleteAsync(item, User);
        TempData.Ok($"Report deleted. {item.Code} is off the board.");
        return Redirect(ItemService.IsReporter(item, User) ? "/profile" : "/");
    }

    [Authorize]
    [HttpPost("{id:int}/close")]
    public Task<IActionResult> Close(int id) =>
        StatusAction(id, (item) => _service.CloseAsync(item, User), "Report closed. It no longer shows on the board.");

    [Authorize]
    [HttpPost("{id:int}/reopen")]
    public Task<IActionResult> Reopen(int id) =>
        StatusAction(id, (item) => _service.ReopenAsync(item, User), "Report reopened. It is back on the board.");

    [Authorize]
    [HttpPost("{id:int}/recovered")]
    public Task<IActionResult> Recovered(int id) =>
        StatusAction(id, (item) => _service.MarkRecoveredAsync(item, User), "Marked as recovered. Glad you got it back.");

    private async Task<IActionResult> StatusAction(int id, Func<Item, Task> action, string message)
    {
        var item = await _items.FindByIdAsync(id);
        if (item == null) return NotFound();
        await action(item);
        TempData.Ok(message);
        TempData["stamp"] = true;
        return Redirect($"/items/{id}");
    }

    /// <summary>Checks the parts the annotations cannot (date range, lists, SKK post). Returns null when the form has errors.</summary>
    private async Task<Item?> ValidateAsync(ItemFormViewModel vm)
    {
        vm.Title = vm.Title?.Trim();
        vm.LocationDetail = string.IsNullOrWhiteSpace(vm.LocationDetail) ? null : vm.LocationDetail.Trim();
        vm.Description = string.IsNullOrWhiteSpace(vm.Description) ? null : vm.Description.Trim();
        // Model binding ran before trimming; check the trimmed title again.
        if (vm.Title != null && vm.Title.Length is > 0 and < 3 && ModelState.GetFieldValidationState(nameof(vm.Title)) != Microsoft.AspNetCore.Mvc.ModelBinding.ModelValidationState.Invalid)
            ModelState.AddModelError(nameof(vm.Title), "Add a few more words so people can recognise it.");

        var today = Fmt.TodayWib;
        if (vm.EventDate.HasValue && vm.EventDate > today)
            ModelState.AddModelError(nameof(vm.EventDate), "That date is in the future. Use the day it happened.");
        else if (vm.EventDate.HasValue && vm.EventDate < today.AddYears(-1))
            ModelState.AddModelError(nameof(vm.EventDate), "Ketemu keeps reports from the last 12 months. Pick a more recent date.");

        if (vm.CategoryId.HasValue && !await _categories.ExistsAsync(vm.CategoryId.Value))
            ModelState.AddModelError(nameof(vm.CategoryId), "That category no longer exists. Pick another one.");
        if (vm.LocationId.HasValue && await _locations.FindByIdAsync(vm.LocationId.Value) == null)
            ModelState.AddModelError(nameof(vm.LocationId), "That place no longer exists. Pick another one.");

        if (vm.Kind != "found") vm.HeldAtId = null;
        if (vm.HeldAtId.HasValue)
        {
            var post = await _locations.FindByIdAsync(vm.HeldAtId.Value);
            if (post is not { IsSkkPost: true })
                ModelState.AddModelError(nameof(vm.HeldAtId), "Pick one of the SKK posts, or leave it empty if you still have the item.");
        }

        if (!ModelState.IsValid) return null;
        return new Item
        {
            Title = vm.Title!,
            CategoryId = vm.CategoryId!.Value,
            LocationId = vm.LocationId!.Value,
            LocationDetail = vm.LocationDetail,
            EventDate = vm.EventDate!.Value,
            HeldAtId = vm.HeldAtId,
            Description = vm.Description,
        };
    }

    private async Task<IActionResult> FormView(ItemFormViewModel vm)
    {
        vm.Categories = await _categories.ListAllAsync();
        vm.Locations = await _locations.ListAllAsync();
        vm.Posts = await _locations.ListPostsAsync();
        if (vm.Editing) vm.ExistingPhotos = await _photos.ListByItemAsync(vm.Id);
        if (!ModelState.IsValid) Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
        return View("Form", vm);
    }
}
