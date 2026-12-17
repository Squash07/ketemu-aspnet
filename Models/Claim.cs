using Ketemu.Helpers;

namespace Ketemu.Models;

public class Claim
{
    public int Id { get; set; }
    public int ItemId { get; set; }
    public string ItemCode { get; set; } = "";
    public string ItemTitle { get; set; } = "";
    public string ItemStatus { get; set; } = "";
    public int FinderId { get; set; }
    public string FinderName { get; set; } = "";
    public string FinderEmail { get; set; } = "";
    public string? FinderPhone { get; set; }
    public string? HeldAtName { get; set; }
    public int ClaimantId { get; set; }
    public string ClaimantName { get; set; } = "";
    public string ClaimantEmail { get; set; } = "";
    public string? ClaimantPhone { get; set; }
    public string Proof { get; set; } = "";
    public int? MeetLocationId { get; set; }
    public string? MeetLocationName { get; set; }
    public string Status { get; set; } = "pending";
    public DateTime CreatedAt { get; set; }
    public DateTime? DecidedAt { get; set; }

    /// <summary>Position of this claim among all claims on the item, starting at 1.</summary>
    public int Seq { get; set; }

    public string Stub => Seq.ToString("00");

    /// <summary>Ticket number, for example KTM-0403-01.</summary>
    public string Number => $"{ItemCode}-{Stub}";

    public bool IsPending => Status == "pending";
    public bool IsApproved => Status == "approved";
    public bool IsActive => IsPending || IsApproved;

    public string StatusLabel => Status switch
    {
        "rejected" => "Rejected",
        _ => char.ToUpperInvariant(Status[0]) + Status[1..],
    };

    /// <summary>The post where the handover happens: the one the claimant picked, or the one holding the item.</summary>
    public string? PickupPost => MeetLocationName ?? HeldAtName;

    public string StatusLine => Status switch
    {
        "pending" => "Waiting for the finder's answer",
        "approved" => ItemStatus == "returned" ? "Handed over. This item is back with its owner." : "Approved. Meet the finder at the pickup post.",
        "rejected" => "Not approved by the finder",
        _ => "Cancelled by the claimant",
    };

    public string Filed => Fmt.Ago(CreatedAt);
    public string FiledDate => Fmt.Date(DateOnly.FromDateTime(CreatedAt));
    public string? Decided => DecidedAt.HasValue ? Fmt.Ago(DecidedAt.Value) : null;
}
