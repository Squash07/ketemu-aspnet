using Ketemu.Data.Repositories;
using Ketemu.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace Ketemu.Controllers;

/// <summary>Serves photos from the database and lets the reporter replace, reorder or remove them (R10–R12).</summary>
public class PhotosController : Controller
{
    private readonly PhotoRepository _photos;
    private readonly ItemRepository _items;

    public PhotosController(PhotoRepository photos, ItemRepository items)
    {
        _photos = photos;
        _items = items;
    }

    /// <summary>
    /// Streams the photo with an ETag. "no-cache" makes the browser ask every time, and the server answers
    /// 304 Not Modified while the photo is unchanged, so a replaced photo shows up straight away.
    /// </summary>
    [HttpGet("/photo/{id:int}")]
    public async Task<IActionResult> Show(int id)
    {
        var blob = await _photos.LoadAsync(id);
        if (blob == null) return NotFound();
        var etag = new EntityTagHeaderValue($"\"p{blob.Id}-{blob.Version}\"");
        Response.Headers.CacheControl = "public, no-cache";
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(blob.Content, blob.MimeType, lastModified: null, entityTag: etag);
    }

    [Authorize]
    [HttpPost("/photos/{id:int}/cover")]
    public Task<IActionResult> Cover(int id) => Manage(id, async p =>
    {
        await _photos.MakeCoverAsync(p.ItemId, p.Id);
        TempData.Ok("Cover photo changed.");
    });

    [Authorize]
    [HttpPost("/photos/{id:int}/delete")]
    public Task<IActionResult> Delete(int id) => Manage(id, async p =>
    {
        await _photos.DeleteAsync(p.Id);
        TempData.Ok("Photo removed.");
    });

    [Authorize]
    [HttpPost("/photos/{id:int}/replace")]
    [RequestSizeLimit(8 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 8 * 1024 * 1024)]
    public Task<IActionResult> Replace(int id, IFormFile? photo) => Manage(id, async p =>
    {
        var up = await PhotoUploads.ReadAsync(photo == null ? null : new[] { photo }, 0, ModelState, "photo");
        if (!ModelState.IsValid)
            TempData.Error(ModelState["photo"]!.Errors[0].ErrorMessage);
        else if (up.Count == 0)
            TempData.Error("Choose a photo to put in its place.");
        else
        {
            await _photos.ReplaceAsync(p.Id, up[0]);
            TempData.Ok("Photo replaced.");
        }
    });

    private async Task<IActionResult> Manage(int id, Func<Models.ItemPhoto, Task> action)
    {
        var photo = await _photos.FindAsync(id);
        if (photo == null) return NotFound();
        var item = await _items.FindByIdAsync(photo.ItemId);
        if (item == null) return NotFound();
        ItemService.RequireManage(item, User);
        await action(photo);
        return Redirect($"/items/{item.Id}/edit#photos");
    }
}
