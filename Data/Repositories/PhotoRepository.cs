using Ketemu.Models;
using Ketemu.Services;
using Npgsql;

namespace Ketemu.Data.Repositories;

/// <summary>
/// Item photos, stored in PostgreSQL as BYTEA because free hosting does not keep uploaded files
/// after a restart. The photo with the lowest sort_order is the cover.
/// </summary>
public class PhotoRepository
{
    public const int MaxPerItem = 3;

    private readonly NpgsqlDataSource _db;

    public PhotoRepository(NpgsqlDataSource db)
    {
        _db = db;
    }

    public record Blob(int Id, int ItemId, string MimeType, byte[] Content, long Version);

    public async Task<List<ItemPhoto>> ListByItemAsync(int itemId)
    {
        await using var cmd = _db.CreateCommand(
            "SELECT id, item_id, mime_type, sort_order FROM item_photos WHERE item_id = @item ORDER BY sort_order, id");
        cmd.Parameters.AddWithValue("item", itemId);
        var list = new List<ItemPhoto>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            list.Add(new ItemPhoto { Id = r.GetInt32(0), ItemId = r.GetInt32(1), MimeType = r.GetString(2), SortOrder = r.GetInt16(3) });
        return list;
    }

    public async Task<ItemPhoto?> FindAsync(int id)
    {
        await using var cmd = _db.CreateCommand("SELECT id, item_id, mime_type, sort_order FROM item_photos WHERE id = @id");
        cmd.Parameters.AddWithValue("id", id);
        await using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync()
            ? new ItemPhoto { Id = r.GetInt32(0), ItemId = r.GetInt32(1), MimeType = r.GetString(2), SortOrder = r.GetInt16(3) }
            : null;
    }

    /// <summary>The bytes plus a version number (from created_at) for the ETag.</summary>
    public async Task<Blob?> LoadAsync(int id)
    {
        await using var cmd = _db.CreateCommand(
            "SELECT id, item_id, mime_type, content, (extract(epoch FROM created_at) * 1000)::bigint FROM item_photos WHERE id = @id");
        cmd.Parameters.AddWithValue("id", id);
        await using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync()
            ? new Blob(r.GetInt32(0), r.GetInt32(1), r.GetString(2), (byte[])r[3], r.GetInt64(4))
            : null;
    }

    public async Task<int> CountByItemAsync(int itemId)
    {
        await using var cmd = _db.CreateCommand("SELECT count(*) FROM item_photos WHERE item_id = @item");
        cmd.Parameters.AddWithValue("item", itemId);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    /// <summary>Adds photos after the existing ones. Pass a connection and transaction to run inside a bigger change.</summary>
    public static async Task AddAsync(NpgsqlConnection conn, NpgsqlTransaction? tx, int itemId, IEnumerable<UploadedPhoto> photos)
    {
        foreach (var p in photos)
        {
            await using var cmd = new NpgsqlCommand(
                "INSERT INTO item_photos (item_id, content, mime_type, sort_order) " +
                "VALUES (@item, @content, @mime, (SELECT coalesce(max(sort_order) + 1, 0) FROM item_photos WHERE item_id = @item))", conn, tx);
            cmd.Parameters.AddWithValue("item", itemId);
            cmd.Parameters.AddWithValue("content", p.Bytes);
            cmd.Parameters.AddWithValue("mime", p.MimeType);
            await cmd.ExecuteNonQueryAsync();
        }
    }

    public async Task AddAsync(int itemId, IEnumerable<UploadedPhoto> photos)
    {
        await using var conn = await _db.OpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();
        await AddAsync(conn, tx, itemId, photos);
        await tx.CommitAsync();
    }

    /// <summary>Replacing also updates created_at, so the ETag changes and browsers load the new picture.</summary>
    public async Task ReplaceAsync(int id, UploadedPhoto photo)
    {
        await using var cmd = _db.CreateCommand(
            "UPDATE item_photos SET content = @content, mime_type = @mime, created_at = clock_timestamp() WHERE id = @id");
        cmd.Parameters.AddWithValue("content", photo.Bytes);
        cmd.Parameters.AddWithValue("mime", photo.MimeType);
        cmd.Parameters.AddWithValue("id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>Puts the chosen photo first and keeps the others in their order behind it.</summary>
    public async Task MakeCoverAsync(int itemId, int photoId)
    {
        await using var cmd = _db.CreateCommand(
            "UPDATE item_photos p SET sort_order = o.n FROM (" +
            "  SELECT id, (row_number() OVER (ORDER BY (id = @photo) DESC, sort_order, id) - 1)::smallint AS n " +
            "  FROM item_photos WHERE item_id = @item) o " +
            "WHERE p.id = o.id");
        cmd.Parameters.AddWithValue("photo", photoId);
        cmd.Parameters.AddWithValue("item", itemId);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task DeleteAsync(int id)
    {
        await using var cmd = _db.CreateCommand("DELETE FROM item_photos WHERE id = @id");
        cmd.Parameters.AddWithValue("id", id);
        await cmd.ExecuteNonQueryAsync();
    }
}
