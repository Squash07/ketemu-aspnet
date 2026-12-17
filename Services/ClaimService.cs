using System.Security.Claims;
using Ketemu.Data;
using Ketemu.Data.Repositories;
using Ketemu.Models;
using Claim = Ketemu.Models.Claim;
using Npgsql;

namespace Ketemu.Services;

/// <summary>
/// The claim and handover flow (R13–R16): file, edit proof, approve, reject, cancel, mark returned.
/// Every change that touches several rows runs in one transaction.
/// </summary>
public class ClaimService
{
    private readonly NpgsqlDataSource _db;
    private readonly ClaimRepository _claims;
    private readonly LocationRepository _locations;

    public ClaimService(NpgsqlDataSource db, ClaimRepository claims, LocationRepository locations)
    {
        _db = db;
        _claims = claims;
        _locations = locations;
    }

    /// <summary>Returns null when the user may claim the item, or the reason they cannot.</summary>
    public async Task<string?> WhyCannotClaimAsync(Item item, int userId)
    {
        if (!item.IsFound) return "Only found items can be claimed. If this is yours, leave a comment for the person who lost it.";
        if (item.ReporterId == userId) return "You reported this item, so you cannot claim it.";
        if (!item.IsOpen) return "This item is no longer open for claims.";
        if (await _claims.ActiveForAsync(item.Id, userId) != null) return "You already have an active claim on this item.";
        return null;
    }

    public async Task<bool> IsPickupPostAsync(int? locationId)
    {
        if (!locationId.HasValue) return true;
        var l = await _locations.FindByIdAsync(locationId.Value);
        return l is { IsSkkPost: true };
    }

    public async Task<int> FileAsync(Item item, ClaimsPrincipal user, string claimantName, string proof, int? meetId)
    {
        var why = await WhyCannotClaimAsync(item, user.UserId());
        if (why != null)
            throw item.ReporterId == user.UserId() ? ServiceException.Forbidden(why) : ServiceException.Conflict(why);
        try
        {
            return await Tx.RunAsync(_db, async t =>
            {
                var id = await ClaimRepository.CreateAsync(t, item.Id, user.UserId(), proof, meetId);
                await NotificationRepository.AddAsync(t, item.ReporterId, item.Id, $"{claimantName} filed a claim on your item {item.Code}.");
                return id;
            });
        }
        catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            // The partial unique index ux_claims_active stops a second active claim, even from two tabs at once.
            throw ServiceException.Conflict("You already have an active claim on this item.");
        }
    }

    public static bool CanView(Claim c, ClaimsPrincipal user) =>
        c.ClaimantId == user.UserId() || c.FinderId == user.UserId() || user.IsAdmin();

    public async Task EditProofAsync(Claim c, ClaimsPrincipal user, string proof, int? meetId)
    {
        if (c.ClaimantId != user.UserId()) throw ServiceException.Forbidden("Only the person who filed this claim can edit it.");
        if (!c.IsPending || !await _claims.UpdateProofAsync(c.Id, proof, meetId))
            throw ServiceException.Conflict("This claim has been decided, so the proof can no longer be changed.");
    }

    private static void RequireFinder(Claim c, ClaimsPrincipal user)
    {
        if (c.FinderId != user.UserId()) throw ServiceException.Forbidden("Only the person who found this item can decide on claims.");
    }

    /// <summary>
    /// Approves one claim: the claim becomes approved, the item becomes claimed, the other pending claims
    /// are rejected, and everyone involved is notified. All or nothing.
    /// </summary>
    public async Task ApproveAsync(Claim c, ClaimsPrincipal user)
    {
        RequireFinder(c, user);
        if (!c.IsPending || c.ItemStatus != "open") throw ServiceException.Conflict("This claim can no longer be approved.");
        var post = c.PickupPost ?? "the SKK post you agree on";
        await Tx.RunAsync(_db, async t =>
        {
            if (!await ClaimRepository.SetStatusAsync(t, c.Id, "approved", "pending"))
                throw ServiceException.Conflict("This claim can no longer be approved.");
            await ItemRepository.UpdateStatusAsync(t, c.ItemId, "claimed");
            await NotificationRepository.AddAsync(t, c.ClaimantId, c.ItemId, $"Your claim {c.Number} was approved. Pick it up at {post}.");
            foreach (var other in await ClaimRepository.RejectOthersAsync(t, c.ItemId, c.Id))
                await NotificationRepository.AddAsync(t, other, c.ItemId,
                    $"Your claim on {c.ItemCode} was not approved. The finder matched it to someone else.");
            await NotificationRepository.NotifyWatchersAsync(t, c.ItemId, $"{c.ItemCode} {c.ItemTitle} has been claimed.", c.ClaimantId, user.UserId());
        });
    }

    public async Task RejectAsync(Claim c, ClaimsPrincipal user)
    {
        RequireFinder(c, user);
        if (!c.IsPending) throw ServiceException.Conflict("Only a pending claim can be rejected.");
        await Tx.RunAsync(_db, async t =>
        {
            if (!await ClaimRepository.SetStatusAsync(t, c.Id, "rejected", "pending"))
                throw ServiceException.Conflict("Only a pending claim can be rejected.");
            await NotificationRepository.AddAsync(t, c.ClaimantId, c.ItemId,
                $"Your claim {c.Number} was not approved. You can comment on the item to add more detail.");
        });
    }

    /// <summary>The claimant withdraws. If the claim was already approved, the item goes back on the board.</summary>
    public async Task CancelAsync(Claim c, ClaimsPrincipal user)
    {
        if (c.ClaimantId != user.UserId()) throw ServiceException.Forbidden("Only the person who filed this claim can cancel it.");
        if (!c.IsActive || c.ItemStatus == "returned") throw ServiceException.Conflict("This claim can no longer be cancelled.");
        await Tx.RunAsync(_db, async t =>
        {
            if (!await ClaimRepository.SetStatusAsync(t, c.Id, "cancelled", "pending", "approved"))
                throw ServiceException.Conflict("This claim can no longer be cancelled.");
            if (c.IsApproved && c.ItemStatus == "claimed")
                await ItemRepository.UpdateStatusAsync(t, c.ItemId, "open");
            await NotificationRepository.AddAsync(t, c.FinderId, c.ItemId, $"{c.ClaimantName} cancelled claim {c.Number}.");
        });
    }

    /// <summary>The finder confirms the handover: the item becomes returned and the owner is notified.</summary>
    public async Task MarkReturnedAsync(Item item, ClaimsPrincipal user)
    {
        if (item.ReporterId != user.UserId()) throw ServiceException.Forbidden("Only the person who found this item can mark it returned.");
        if (item.Status != "claimed") throw ServiceException.Conflict("Approve a claim before marking the item returned.");
        var approved = await _claims.ApprovedForAsync(item.Id);
        await Tx.RunAsync(_db, async t =>
        {
            await ItemRepository.UpdateStatusAsync(t, item.Id, "returned");
            if (approved != null)
                await NotificationRepository.AddAsync(t, approved.ClaimantId, item.Id,
                    $"{item.Code} {item.Title} was marked returned. Glad it found its way back.");
            await NotificationRepository.NotifyWatchersAsync(t, item.Id, $"{item.Code} {item.Title} was returned to its owner.",
                user.UserId(), approved?.ClaimantId ?? 0);
        });
    }
}
