using System.Security.Claims;
using Ketemu.Data.Repositories;
using Ketemu.Models;

namespace Ketemu.Services;

/// <summary>Ownership and status rules for item reports (R6–R9). The reporter or an admin may change a report.</summary>
public class ItemService
{
    private readonly ItemRepository _items;
    private readonly NotificationRepository _notes;
    private readonly PhotoRepository _photos;

    public ItemService(ItemRepository items, NotificationRepository notes, PhotoRepository photos)
    {
        _items = items;
        _notes = notes;
        _photos = photos;
    }

    public static bool IsReporter(Item item, ClaimsPrincipal user) => item.ReporterId == user.UserId();

    public static bool CanManage(Item item, ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true && (IsReporter(item, user) || user.IsAdmin());

    public static void RequireManage(Item item, ClaimsPrincipal user)
    {
        if (!CanManage(item, user))
            throw ServiceException.Forbidden("Only the person who posted this item, or the SKK desk, can change it.");
    }

    public Task<int> CreateAsync(Item item, IReadOnlyCollection<UploadedPhoto> photos) => _items.CreateAsync(item, photos);

    public async Task UpdateAsync(Item current, Item changed, IReadOnlyCollection<UploadedPhoto> newPhotos, ClaimsPrincipal user)
    {
        RequireManage(current, user);
        changed.Id = current.Id;
        await _items.UpdateAsync(changed);
        if (newPhotos.Count > 0) await _photos.AddAsync(current.Id, newPhotos);
        await _notes.NotifyWatchersAsync(current.Id, $"The details of {current.Code} were updated.", user.UserId());
    }

    public async Task DeleteAsync(Item item, ClaimsPrincipal user)
    {
        RequireManage(item, user);
        await _items.DeleteAsync(item.Id);
    }

    public async Task CloseAsync(Item item, ClaimsPrincipal user)
    {
        RequireManage(item, user);
        if (!item.IsOpen) throw ServiceException.Conflict("Only an open report can be closed.");
        await _items.UpdateStatusAsync(item.Id, "closed");
        await _notes.NotifyWatchersAsync(item.Id, $"{item.Code} was closed and taken off the board.", user.UserId());
    }

    public async Task ReopenAsync(Item item, ClaimsPrincipal user)
    {
        RequireManage(item, user);
        if (item.Status != "closed") throw ServiceException.Conflict("Only a closed report can be reopened.");
        await _items.UpdateStatusAsync(item.Id, "open");
        await _notes.NotifyWatchersAsync(item.Id, $"{item.Code} is back on the board.", user.UserId());
    }

    /// <summary>The owner of a lost item says they have it back.</summary>
    public async Task MarkRecoveredAsync(Item item, ClaimsPrincipal user)
    {
        RequireManage(item, user);
        if (!item.IsLost || !item.IsOpen) throw ServiceException.Conflict("Only an open lost report can be marked as recovered.");
        await _items.UpdateStatusAsync(item.Id, "returned");
        await _notes.NotifyWatchersAsync(item.Id, $"{item.Code} {item.Title} is back with its owner.", user.UserId());
    }
}
