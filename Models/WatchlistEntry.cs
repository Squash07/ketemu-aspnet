using Ketemu.Helpers;

namespace Ketemu.Models;

/// <summary>One saved item in a user's watchlist, with their private note (table watchlist).</summary>
public class WatchlistEntry
{
    public required Item Item { get; init; }
    public string? Note { get; init; }
    public DateTime CreatedAt { get; init; }

    public string Saved => Fmt.Ago(CreatedAt);
}
