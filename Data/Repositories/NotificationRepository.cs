using Ketemu.Models;
using Npgsql;

namespace Ketemu.Data.Repositories;

/// <summary>All SQL for the notifications table (R23). Every read and change is limited to the owner's rows.</summary>
public class NotificationRepository
{
    private readonly NpgsqlDataSource _db;

    public NotificationRepository(NpgsqlDataSource db)
    {
        _db = db;
    }

    public async Task<int> CountUnreadAsync(int userId)
    {
        await using var cmd = _db.CreateCommand("SELECT count(*) FROM notifications WHERE user_id = @id AND NOT is_read");
        cmd.Parameters.AddWithValue("id", userId);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    /// <summary>A user's notifications, newest first.</summary>
    public async Task<List<Notification>> ListByUserAsync(int userId, int limit, int offset)
    {
        await using var cmd = _db.CreateCommand(
            "SELECT n.id, n.user_id, n.item_id, i.code, n.message, n.is_read, n.created_at " +
            "FROM notifications n LEFT JOIN items i ON i.id = n.item_id " +
            "WHERE n.user_id = @u ORDER BY n.created_at DESC, n.id DESC LIMIT @limit OFFSET @offset");
        cmd.Parameters.AddWithValue("u", userId);
        cmd.Parameters.AddWithValue("limit", limit);
        cmd.Parameters.AddWithValue("offset", offset);
        var list = new List<Notification>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            list.Add(new Notification
            {
                Id = r.GetInt32(0),
                UserId = r.GetInt32(1),
                ItemId = r.IsDBNull(2) ? null : r.GetInt32(2),
                ItemCode = r.IsDBNull(3) ? null : r.GetString(3),
                Message = r.GetString(4),
                IsRead = r.GetBoolean(5),
                CreatedAt = r.GetDateTime(6),
            });
        }
        return list;
    }

    public async Task<long> CountByUserAsync(int userId)
    {
        await using var cmd = _db.CreateCommand("SELECT count(*) FROM notifications WHERE user_id = @u");
        cmd.Parameters.AddWithValue("u", userId);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync());
    }

    /// <summary>Returns false when the notification is not this user's.</summary>
    public Task<bool> MarkReadAsync(int id, int userId) =>
        ChangeOneAsync("UPDATE notifications SET is_read = true WHERE id = @id AND user_id = @u", id, userId);

    public Task<bool> DeleteAsync(int id, int userId) =>
        ChangeOneAsync("DELETE FROM notifications WHERE id = @id AND user_id = @u", id, userId);

    public async Task<int> MarkAllReadAsync(int userId)
    {
        await using var cmd = _db.CreateCommand("UPDATE notifications SET is_read = true WHERE user_id = @u AND NOT is_read");
        cmd.Parameters.AddWithValue("u", userId);
        return await cmd.ExecuteNonQueryAsync();
    }

    public async Task<int> ClearAsync(int userId)
    {
        await using var cmd = _db.CreateCommand("DELETE FROM notifications WHERE user_id = @u");
        cmd.Parameters.AddWithValue("u", userId);
        return await cmd.ExecuteNonQueryAsync();
    }

    private async Task<bool> ChangeOneAsync(string sql, int id, int userId)
    {
        await using var cmd = _db.CreateCommand(sql);
        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("u", userId);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    /// <summary>Adds one notification as part of a bigger change.</summary>
    public static async Task AddAsync(Tx t, int userId, int? itemId, string message)
    {
        await using var cmd = t.Command("INSERT INTO notifications (user_id, item_id, message) VALUES (@u, @item, @msg)");
        cmd.Parameters.AddWithValue("u", userId);
        cmd.Parameters.AddWithValue("item", (object?)itemId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("msg", message.Length > 200 ? message[..200] : message);
        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>Tells everyone watching the item, except the given users, as part of a bigger change.</summary>
    public static async Task NotifyWatchersAsync(Tx t, int itemId, string message, params int[] except)
    {
        await using var cmd = t.Command(
            "INSERT INTO notifications (user_id, item_id, message) " +
            "SELECT w.user_id, w.item_id, @msg FROM watchlist w WHERE w.item_id = @item AND NOT (w.user_id = ANY(@except))");
        cmd.Parameters.AddWithValue("msg", message.Length > 200 ? message[..200] : message);
        cmd.Parameters.AddWithValue("item", itemId);
        cmd.Parameters.AddWithValue("except", except);
        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>Tells everyone watching the item, except the person who made the change.</summary>
    public async Task NotifyWatchersAsync(int itemId, string message, int exceptUserId)
    {
        await using var cmd = _db.CreateCommand(
            "INSERT INTO notifications (user_id, item_id, message) " +
            "SELECT w.user_id, w.item_id, @msg FROM watchlist w WHERE w.item_id = @item AND w.user_id <> @except");
        cmd.Parameters.AddWithValue("msg", message.Length > 200 ? message[..200] : message);
        cmd.Parameters.AddWithValue("item", itemId);
        cmd.Parameters.AddWithValue("except", exceptUserId);
        await cmd.ExecuteNonQueryAsync();
    }
}
