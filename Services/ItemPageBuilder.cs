using System.Security.Claims;
using Ketemu.Data.Repositories;
using Ketemu.Models;
using Claim = Ketemu.Models.Claim;
using Ketemu.Models.ViewModels;

namespace Ketemu.Services;

/// <summary>Collects everything the item page shows. Used by ItemsController and, after a failed claim or comment, by ClaimsController and CommentsController.</summary>
public class ItemPageBuilder
{
    private readonly UserRepository _users;
    private readonly PhotoRepository _photos;
    private readonly ClaimRepository _claims;
    private readonly LocationRepository _locations;
    private readonly ClaimService _claimService;
    private readonly CommentRepository _comments;
    private readonly WatchlistRepository _watchlist;

    public ItemPageBuilder(UserRepository users, PhotoRepository photos, ClaimRepository claims,
        LocationRepository locations, ClaimService claimService, CommentRepository comments, WatchlistRepository watchlist)
    {
        _comments = comments;
        _watchlist = watchlist;
        _users = users;
        _photos = photos;
        _claims = claims;
        _locations = locations;
        _claimService = claimService;
    }

    public async Task<ItemDetailViewModel> BuildAsync(Item item, ClaimsPrincipal user, int? photoId = null,
        ClaimFormViewModel? claimForm = null, bool pressStamp = false, string? commentDraft = null)
    {
        var signedIn = user.Identity?.IsAuthenticated == true;
        var isReporter = signedIn && ItemService.IsReporter(item, user);
        var (posted, returned) = await _users.StatsAsync(item.ReporterId);
        var gallery = await _photos.ListByItemAsync(item.Id);

        Claim? myClaim = null;
        string? block = null;
        if (signedIn && !isReporter && item.IsFound)
        {
            myClaim = await _claims.ActiveForAsync(item.Id, user.UserId());
            if (myClaim == null) block = await _claimService.WhyCannotClaimAsync(item, user.UserId());
        }

        return new ItemDetailViewModel
        {
            Item = item,
            CanManage = ItemService.CanManage(item, user),
            IsReporter = isReporter,
            ReporterPosted = posted,
            ReporterReturned = returned,
            PressStamp = pressStamp,
            Photos = gallery,
            CurrentPhoto = gallery.FirstOrDefault(p => p.Id == photoId) ?? gallery.FirstOrDefault(),
            SignedIn = signedIn,
            Incoming = isReporter || (user.IsAdmin() && item.IsFound) ? await _claims.ListByItemAsync(item.Id) : new(),
            MyClaim = myClaim,
            ClaimBlock = block,
            ClaimForm = claimForm ?? new ClaimFormViewModel { MeetLocationId = item.HeldAtId },
            Posts = item.IsFound ? await _locations.ListPostsAsync() : new(),
            MeId = signedIn ? user.UserId() : null,
            IsAdmin = signedIn && user.IsAdmin(),
            Comments = await _comments.ListByItemAsync(item.Id),
            CommentDraft = commentDraft,
            Watching = signedIn && await _watchlist.IsWatchingAsync(user.UserId(), item.Id),
        };
    }
}
