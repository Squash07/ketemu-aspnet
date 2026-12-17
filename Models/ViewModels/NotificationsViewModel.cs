using Ketemu.Helpers;

namespace Ketemu.Models.ViewModels;

public class NotificationsViewModel
{
    public List<Notification> Notes { get; init; } = new();
    public required Paging Paging { get; init; }
    public int Unread { get; init; }

    public string Link(int page) => page > 1 ? $"/notifications?page={page}" : "/notifications";
}
