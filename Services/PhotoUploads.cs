using Ketemu.Data.Repositories;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Ketemu.Services;

/// <summary>A checked photo, ready to be stored.</summary>
public record UploadedPhoto(byte[] Bytes, string MimeType);

/// <summary>
/// Reads and checks uploaded photos: JPG, PNG or WebP (checked by the file signature, not the name),
/// at most 1 MB each and at most 3 per item. Problems are added to ModelState under the given field.
/// </summary>
public static class PhotoUploads
{
    public const int MaxBytes = 1_048_576;

    public static async Task<List<UploadedPhoto>> ReadAsync(IEnumerable<IFormFile>? files, int alreadyStored,
        ModelStateDictionary state, string field)
    {
        var list = new List<UploadedPhoto>();
        var sent = (files ?? Enumerable.Empty<IFormFile>()).Where(f => f.Length > 0).ToList();
        foreach (var f in sent)
        {
            var name = string.IsNullOrEmpty(f.FileName) ? "That file" : Path.GetFileName(f.FileName);
            if (f.Length > MaxBytes)
            {
                state.AddModelError(field, $"{name} is larger than 1 MB. Max 1 MB per photo.");
                continue;
            }
            using var ms = new MemoryStream();
            await f.CopyToAsync(ms);
            var bytes = ms.ToArray();
            var mime = Sniff(bytes);
            if (mime == null)
            {
                state.AddModelError(field, $"{name} is not a JPG, PNG or WebP image.");
                continue;
            }
            list.Add(new UploadedPhoto(bytes, mime));
        }
        if (alreadyStored + sent.Count > PhotoRepository.MaxPerItem)
        {
            var room = Math.Max(0, PhotoRepository.MaxPerItem - alreadyStored);
            state.AddModelError(field, room == 0
                ? "Max 3 photos per item. This item already has 3; remove one before adding another."
                : $"Max 3 photos per item. You can add {room} more.");
        }
        return list;
    }

    /// <summary>Checks the first bytes of the file instead of trusting the file name or the browser's content type.</summary>
    public static string? Sniff(byte[] b)
    {
        if (b.Length > 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return "image/jpeg";
        if (b.Length > 8 && b[0] == 0x89 && b[1] == (byte)'P' && b[2] == (byte)'N' && b[3] == (byte)'G') return "image/png";
        if (b.Length > 12 && b[0] == (byte)'R' && b[1] == (byte)'I' && b[2] == (byte)'F' && b[3] == (byte)'F'
            && b[8] == (byte)'W' && b[9] == (byte)'E' && b[10] == (byte)'B' && b[11] == (byte)'P') return "image/webp";
        return null;
    }
}
