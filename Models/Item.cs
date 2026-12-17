using Ketemu.Helpers;

namespace Ketemu.Models;

public class Item
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public int ReporterId { get; set; }
    public string ReporterName { get; set; } = "";
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = "";
    public string CategoryIcon { get; set; } = "box";
    public int LocationId { get; set; }
    public string LocationName { get; set; } = "";
    public string Kind { get; set; } = "lost";
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public string? LocationDetail { get; set; }
    public DateOnly EventDate { get; set; }
    public int? HeldAtId { get; set; }
    public string? HeldAtName { get; set; }
    public string Status { get; set; } = "open";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int? CoverPhotoId { get; set; }
    public int PhotoCount { get; set; }

    public bool IsLost => Kind == "lost";
    public bool IsFound => Kind == "found";
    public bool IsOpen => Status == "open";
    public string KindLabel => IsFound ? "Found" : "Lost";
    public string StatusLabel => char.ToUpperInvariant(Status[0]) + Status[1..];

    /// <summary>CSS class of the stamp. An open stamp takes the colour of the kind (red for lost, blue for found).</summary>
    public string StampClass => IsOpen ? Kind : Status;

    public string Icon => Icons.Guess(Title, CategoryIcon);
    public string Place => string.IsNullOrWhiteSpace(LocationDetail) ? LocationName : $"{LocationName}, {LocationDetail}";
    public string DateShort => Fmt.DayMonth(EventDate);
    public string DateLong => Fmt.LongDate(EventDate);
    public string Posted => Fmt.Ago(CreatedAt);
    public string ReporterFirstName => ReporterName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? ReporterName;

    /// <summary>Small, stable tilt between -2.5 and 2.5 degrees, so the board looks hand-pinned.</summary>
    public string Tilt => ((((Id * 37 + 11) % 11 + 11) % 11 - 5) / 2.0).ToString(System.Globalization.CultureInfo.InvariantCulture);

    public string StampTilt => ((((Id * 53 + 7) % 9 + 9) % 9 - 4) * 2 + (IsLost ? -3 : 4)).ToString();
}

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Icon { get; set; } = "box";
    public int ItemCount { get; set; }
    public DateTime CreatedAt { get; set; }

    public string Added => Fmt.Date(DateOnly.FromDateTime(CreatedAt));
}

public class Location
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Zone { get; set; }
    public bool IsSkkPost { get; set; }
    public int ItemCount { get; set; }
}

public class ItemPhoto
{
    public int Id { get; set; }
    public int ItemId { get; set; }
    public string MimeType { get; set; } = "";
    public int SortOrder { get; set; }
}
