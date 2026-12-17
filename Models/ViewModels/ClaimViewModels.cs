using System.ComponentModel.DataAnnotations;

namespace Ketemu.Models.ViewModels;

public class ClaimFormViewModel
{
    [Required(ErrorMessage = "Describe something only the owner would know, like a sticker or what is inside.")]
    [StringLength(1000, ErrorMessage = "Max 1000 characters.")]
    [MinLength(15, ErrorMessage = "Add a little more detail so the finder can be sure it is yours.")]
    public string? Proof { get; set; }

    public int? MeetLocationId { get; set; }
}

public class ClaimTicketViewModel
{
    public required Claim Claim { get; init; }
    public bool IsClaimant { get; init; }
    public bool IsFinder { get; init; }
}

public class ClaimEditViewModel
{
    public required Claim Claim { get; init; }
    public required ClaimFormViewModel Form { get; init; }
    public List<Location> Posts { get; init; } = new();
}
