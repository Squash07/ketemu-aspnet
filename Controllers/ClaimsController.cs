using Ketemu.Data.Repositories;
using Ketemu.Models;
using Ketemu.Models.ViewModels;
using Ketemu.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ketemu.Controllers;

/// <summary>Claims and the handover at the SKK post (R13–R16).</summary>
[Authorize]
public class ClaimsController : Controller
{
    private readonly ClaimRepository _claims;
    private readonly ItemRepository _items;
    private readonly LocationRepository _locations;
    private readonly UserRepository _users;
    private readonly ClaimService _service;

    public ClaimsController(ClaimRepository claims, ItemRepository items, LocationRepository locations,
        UserRepository users, ClaimService service)
    {
        _claims = claims;
        _items = items;
        _locations = locations;
        _users = users;
        _service = service;
    }

    [HttpGet("/claims")]
    public async Task<IActionResult> Index() => View(await _claims.ListByClaimantAsync(User.UserId()));

    /// <summary>File a claim from the item page.</summary>
    [HttpPost("/items/{id:int}/claims")]
    public async Task<IActionResult> Create(int id, ClaimFormViewModel form, [FromServices] ItemPageBuilder page)
    {
        var item = await _items.FindByIdAsync(id);
        if (item == null) return NotFound();
        form.Proof = form.Proof?.Trim();
        if (!await _service.IsPickupPostAsync(form.MeetLocationId))
            ModelState.AddModelError(nameof(form.MeetLocationId), "Pick one of the SKK posts for the pickup.");
        if (!ModelState.IsValid)
        {
            // Ownership and duplicate checks come first, so the right answer is given even with an empty form.
            var why = await _service.WhyCannotClaimAsync(item, User.UserId());
            if (why != null) throw item.ReporterId == User.UserId() ? ServiceException.Forbidden(why) : ServiceException.Conflict(why);
            Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
            return View("~/Views/Items/Detail.cshtml", await page.BuildAsync(item, User, claimForm: form));
        }
        var me = (await _users.FindByIdAsync(User.UserId()))!;
        var claimId = await _service.FileAsync(item, User, me.FullName, form.Proof!, form.MeetLocationId);
        var c = await _claims.FindByIdAsync(claimId);
        TempData.Ok($"Claim filed. Your ticket is {c!.Number}.");
        return Redirect($"/claims/{claimId}");
    }

    [HttpGet("/claims/{id:int}")]
    public async Task<IActionResult> Ticket(int id)
    {
        var c = await LoadAsync(id);
        return View(new ClaimTicketViewModel { Claim = c, IsClaimant = c.ClaimantId == User.UserId(), IsFinder = c.FinderId == User.UserId() });
    }

    [HttpGet("/claims/{id:int}/edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var c = await LoadAsync(id);
        if (c.ClaimantId != User.UserId()) return Forbid();
        if (!c.IsPending)
        {
            TempData.Error("This claim has been decided, so the proof can no longer be changed.");
            return Redirect($"/claims/{id}");
        }
        return View(new ClaimEditViewModel
        {
            Claim = c,
            Form = new ClaimFormViewModel { Proof = c.Proof, MeetLocationId = c.MeetLocationId },
            Posts = await _locations.ListPostsAsync(),
        });
    }

    [HttpPost("/claims/{id:int}/edit")]
    public async Task<IActionResult> Edit(int id, ClaimFormViewModel form)
    {
        var c = await LoadAsync(id);
        form.Proof = form.Proof?.Trim();
        if (!await _service.IsPickupPostAsync(form.MeetLocationId))
            ModelState.AddModelError(nameof(form.MeetLocationId), "Pick one of the SKK posts for the pickup.");
        if (!ModelState.IsValid)
        {
            if (c.ClaimantId != User.UserId()) return Forbid();
            Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
            return View(new ClaimEditViewModel { Claim = c, Form = form, Posts = await _locations.ListPostsAsync() });
        }
        await _service.EditProofAsync(c, User, form.Proof!, form.MeetLocationId);
        TempData.Ok("Claim updated.");
        return Redirect($"/claims/{id}");
    }

    [HttpPost("/claims/{id:int}/approve")]
    public async Task<IActionResult> Approve(int id)
    {
        var c = await LoadAsync(id);
        await _service.ApproveAsync(c, User);
        TempData.Ok($"Claim approved. {c.ClaimantName} can now see where to meet you.");
        TempData["stamp"] = true;
        return Redirect($"/items/{c.ItemId}#claim");
    }

    [HttpPost("/claims/{id:int}/reject")]
    public async Task<IActionResult> Reject(int id)
    {
        var c = await LoadAsync(id);
        await _service.RejectAsync(c, User);
        TempData.Ok("Claim rejected.");
        return Redirect($"/items/{c.ItemId}#claim");
    }

    [HttpPost("/claims/{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id)
    {
        var c = await LoadAsync(id);
        await _service.CancelAsync(c, User);
        TempData.Ok($"Claim {c.Number} cancelled.");
        return Redirect("/claims");
    }

    /// <summary>The finder confirms the item was handed over.</summary>
    [HttpPost("/items/{id:int}/returned")]
    public async Task<IActionResult> Returned(int id)
    {
        var item = await _items.FindByIdAsync(id);
        if (item == null) return NotFound();
        await _service.MarkReturnedAsync(item, User);
        TempData.Ok("Marked returned. The tag gets its last stamp.");
        TempData["stamp"] = true;
        return Redirect($"/items/{id}");
    }

    /// <summary>Loads a claim and checks that the user is the claimant, the finder or an admin.</summary>
    private async Task<Claim> LoadAsync(int id)
    {
        var c = await _claims.FindByIdAsync(id) ?? throw new NotFoundException();
        if (!ClaimService.CanView(c, User)) throw ServiceException.Forbidden("This claim ticket belongs to someone else.");
        return c;
    }
}
