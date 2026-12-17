using System.ComponentModel.DataAnnotations;
using Ketemu.Data.Repositories;
using Ketemu.Helpers;

namespace Ketemu.Models.ViewModels;

public class ItemFormViewModel
{
    public int Id { get; set; }
    public string? Code { get; set; }

    [Required(ErrorMessage = "Choose whether you lost or found this item.")]
    [RegularExpression("^(lost|found)$", ErrorMessage = "Choose whether you lost or found this item.")]
    public string? Kind { get; set; }

    [Required(ErrorMessage = "Give the item a short name, like Black wallet with KTM.")]
    [StringLength(80, ErrorMessage = "Max 80 characters.")]
    [MinLength(3, ErrorMessage = "Add a few more words so people can recognise it.")]
    public string? Title { get; set; }

    [Required(ErrorMessage = "Pick the category that fits best.")]
    public int? CategoryId { get; set; }

    [Required(ErrorMessage = "Pick where it happened.")]
    public int? LocationId { get; set; }

    [StringLength(120, ErrorMessage = "Max 120 characters.")]
    public string? LocationDetail { get; set; }

    [Required(ErrorMessage = "Add the date.")]
    [DataType(DataType.Date)]
    public DateOnly? EventDate { get; set; }

    public int? HeldAtId { get; set; }

    [StringLength(2000, ErrorMessage = "Max 2000 characters.")]
    public string? Description { get; set; }

    /// <summary>New photos from the file input (up to 3 per item in total).</summary>
    public List<IFormFile>? Photos { get; set; }

    public bool Editing => Id > 0;
    public List<ItemPhoto> ExistingPhotos { get; set; } = new();
    public string? Status { get; set; }

    // Lists for the dropdowns
    public List<Category> Categories { get; set; } = new();
    public List<Location> Locations { get; set; } = new();
    public List<Location> Posts { get; set; } = new();
}

public class BoardViewModel
{
    public required ItemFilter Filter { get; init; }
    public required List<Item> Items { get; init; }
    public required Paging Paging { get; init; }
    public long CountAll { get; init; }
    public long CountLost { get; init; }
    public long CountFound { get; init; }
    public long ReturnedThisMonth { get; init; }
    public List<Category> Categories { get; init; } = new();
    public List<Location> Locations { get; init; } = new();

    /// <summary>Builds a board link that keeps the current filters, with some values changed.</summary>
    public string Link(string? kind = "keep", int? page = null)
    {
        var q = new List<string>();
        var k = kind == "keep" ? Filter.Kind : kind;
        if (!string.IsNullOrEmpty(k)) q.Add("kind=" + k);
        if (Filter.CategoryId.HasValue) q.Add("category=" + Filter.CategoryId);
        if (Filter.LocationId.HasValue) q.Add("place=" + Filter.LocationId);
        if (!string.IsNullOrEmpty(Filter.Status)) q.Add("status=" + Filter.Status);
        if (!string.IsNullOrEmpty(Filter.Q)) q.Add("q=" + Uri.EscapeDataString(Filter.Q));
        if (page.HasValue && page > 1) q.Add("page=" + page);
        return "/" + (q.Count > 0 ? "?" + string.Join("&", q) : "") + "#board";
    }
}

public class ItemDetailViewModel
{
    public required Item Item { get; init; }
    public bool CanManage { get; init; }
    public bool IsReporter { get; init; }
    public int ReporterPosted { get; init; }
    public int ReporterReturned { get; init; }
    public bool PressStamp { get; init; }
    public List<ItemPhoto> Photos { get; init; } = new();
    public ItemPhoto? CurrentPhoto { get; init; }

    // Claims (found items)
    public bool SignedIn { get; init; }
    public List<Claim> Incoming { get; init; } = new();
    public Claim? MyClaim { get; init; }
    public string? ClaimBlock { get; init; }
    public ClaimFormViewModel ClaimForm { get; init; } = new();
    public List<Location> Posts { get; init; } = new();

    // Comments and watchlist
    public int? MeId { get; init; }
    public bool IsAdmin { get; init; }
    public List<Comment> Comments { get; init; } = new();
    public string? CommentDraft { get; init; }
    public bool Watching { get; init; }
}
