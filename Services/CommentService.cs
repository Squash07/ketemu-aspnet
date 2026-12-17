using System.Security.Claims;
using Ketemu.Data;
using Ketemu.Data.Repositories;
using Ketemu.Models;
using Npgsql;

namespace Ketemu.Services;

/// <summary>Sightings and comments (R17). Authors edit and delete their own; admins can delete any.</summary>
public class CommentService
{
    public const int MaxLength = 1000;

    private readonly NpgsqlDataSource _db;
    private readonly CommentRepository _comments;

    public CommentService(NpgsqlDataSource db, CommentRepository comments)
    {
        _db = db;
        _comments = comments;
    }

    /// <summary>Saves the comment and notifies the reporter and the watchers, all in one transaction.</summary>
    public Task<int> PostAsync(Item item, int authorId, string authorName, string body) =>
        Tx.RunAsync(_db, async t =>
        {
            var id = await CommentRepository.CreateAsync(t, item.Id, authorId, body);
            if (item.ReporterId != authorId)
                await NotificationRepository.AddAsync(t, item.ReporterId, item.Id, $"{authorName} commented on your item {item.Code}.");
            await NotificationRepository.NotifyWatchersAsync(t, item.Id,
                $"{authorName} commented on {item.Code}, an item in your watchlist.", authorId, item.ReporterId);
            return id;
        });

    public async Task EditAsync(Comment c, ClaimsPrincipal user, string body)
    {
        if (c.AuthorId != user.UserId()) throw ServiceException.Forbidden("You can only edit your own comments.");
        await _comments.UpdateAsync(c.Id, body);
    }

    public async Task DeleteAsync(Comment c, ClaimsPrincipal user)
    {
        if (c.AuthorId != user.UserId() && !user.IsAdmin()) throw ServiceException.Forbidden("You can only delete your own comments.");
        await _comments.DeleteAsync(c.Id);
    }

    /// <summary>Trims the text and returns the error to show, or null when it is fine.</summary>
    public static string? Check(ref string? body, string emptyMessage)
    {
        body = body?.Trim();
        if (string.IsNullOrEmpty(body)) return emptyMessage;
        if (body.Length > MaxLength) return $"The comment is too long. Max {MaxLength} characters.";
        return null;
    }
}
