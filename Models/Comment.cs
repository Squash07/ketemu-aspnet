using Ketemu.Helpers;

namespace Ketemu.Models;

/// <summary>A sighting or comment on an item (table comments).</summary>
public class Comment
{
    public int Id { get; set; }
    public int ItemId { get; set; }
    public int AuthorId { get; set; }
    public string AuthorName { get; set; } = "";
    public string Body { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public string When => Fmt.Ago(CreatedAt);

    /// <summary>Changed more than a few seconds after it was posted.</summary>
    public bool Edited => UpdatedAt > CreatedAt.AddSeconds(5);
}
