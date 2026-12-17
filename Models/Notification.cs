using Ketemu.Helpers;

namespace Ketemu.Models;

/// <summary>A message for one user, usually about an item (table notifications).</summary>
public class Notification
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int? ItemId { get; set; }
    public string? ItemCode { get; set; }
    public string Message { get; set; } = "";
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }

    public string When => Fmt.Ago(CreatedAt);
}
