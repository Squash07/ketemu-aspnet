using Ketemu.Data.Repositories;
using Ketemu.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ketemu.Controllers;

/// <summary>Sightings and comments on an item (R17).</summary>
[Authorize]
public class CommentsController : Controller
{
    private readonly CommentRepository _comments;
    private readonly ItemRepository _items;
    private readonly UserRepository _users;
    private readonly CommentService _service;

    public CommentsController(CommentRepository comments, ItemRepository items, UserRepository users, CommentService service)
    {
        _comments = comments;
        _items = items;
        _users = users;
        _service = service;
    }

    [HttpPost("/comments")]
    public async Task<IActionResult> Create(int itemId, string? body, [FromServices] ItemPageBuilder page)
    {
        var item = await _items.FindByIdAsync(itemId);
        if (item == null) return NotFound();
        var error = CommentService.Check(ref body, "Write something first, like where and when you saw it.");
        if (error != null)
        {
            ModelState.Clear();
            ModelState.AddModelError("body", error);
            Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
            return View("~/Views/Items/Detail.cshtml", await page.BuildAsync(item, User, commentDraft: body));
        }
        var me = (await _users.FindByIdAsync(User.UserId()))!;
        var id = await _service.PostAsync(item, me.Id, me.FullName, body!);
        TempData.Ok("Comment posted.");
        return Redirect($"/items/{item.Id}#comment-{id}");
    }

    [HttpPost("/comments/{id:int}/edit")]
    public async Task<IActionResult> Edit(int id, string? body)
    {
        var c = await _comments.FindByIdAsync(id);
        if (c == null) return NotFound();
        var error = CommentService.Check(ref body, "A comment cannot be empty. Delete it instead if you want it gone.");
        if (error != null)
        {
            if (c.AuthorId != User.UserId()) return Forbid();
            TempData.Error(error);
        }
        else
        {
            await _service.EditAsync(c, User, body!);
            TempData.Ok("Comment saved.");
        }
        return Redirect($"/items/{c.ItemId}#comment-{c.Id}");
    }

    [HttpPost("/comments/{id:int}/delete")]
    public async Task<IActionResult> Delete(int id)
    {
        var c = await _comments.FindByIdAsync(id);
        if (c == null) return NotFound();
        await _service.DeleteAsync(c, User);
        TempData.Ok("Comment deleted.");
        return Redirect($"/items/{c.ItemId}#comments-title");
    }
}
