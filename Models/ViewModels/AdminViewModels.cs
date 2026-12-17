using System.ComponentModel.DataAnnotations;
using Ketemu.Helpers;

namespace Ketemu.Models.ViewModels;

public class CategoryFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Give the category a name.")]
    [MaxLength(40, ErrorMessage = "Max 40 characters.")]
    public string? Name { get; set; }

    public string? Icon { get; set; } = "box";
}

public class CategoriesViewModel
{
    public List<Category> Categories { get; init; } = new();
    public CategoryFormViewModel Form { get; init; } = new();
}

public class LocationFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Give the location a name, like Perpustakaan Pusat.")]
    [MaxLength(80, ErrorMessage = "Max 80 characters.")]
    public string? Name { get; set; }

    [MaxLength(40, ErrorMessage = "Max 40 characters.")]
    public string? Zone { get; set; }

    public bool SkkPost { get; set; }
}

public class LocationsViewModel
{
    public List<Location> Locations { get; init; } = new();
    public LocationFormViewModel Form { get; init; } = new();
}

public class UsersViewModel
{
    public List<User> Users { get; init; } = new();
    public required Paging Paging { get; init; }
    public string Q { get; init; } = "";
    public int MeId { get; init; }

    public string Link(int page)
    {
        var parts = new List<string>();
        if (Q != "") parts.Add("q=" + Uri.EscapeDataString(Q));
        if (page > 1) parts.Add("page=" + page);
        return "/admin/users" + (parts.Count > 0 ? "?" + string.Join("&", parts) : "");
    }
}

public class LedgerViewModel
{
    public Dictionary<string, long> ByStatus { get; init; } = new();
    public long OpenLost { get; init; }
    public long OpenFound { get; init; }
    public long PendingClaims { get; init; }
    public List<Item> Newest { get; init; } = new();
}
