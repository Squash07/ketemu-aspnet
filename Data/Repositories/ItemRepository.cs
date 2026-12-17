using System.Text;
using Ketemu.Models;
using Ketemu.Services;
using Npgsql;

namespace Ketemu.Data.Repositories;

/// <summary>Board filters. Null or empty means "any".</summary>
public class ItemFilter
{
    public string? Kind { get; set; }
    public int? CategoryId { get; set; }
    public int? LocationId { get; set; }
    public string? Status { get; set; }
    public string? Q { get; set; }
    public int? ReporterId { get; set; }

    /// <summary>Closed reports are hidden from the board unless the status filter asks for them.</summary>
    public bool IncludeClosed { get; set; }

    public bool IsFiltered => !string.IsNullOrEmpty(Kind) || CategoryId.HasValue || LocationId.HasValue
                              || !string.IsNullOrEmpty(Status) || !string.IsNullOrEmpty(Q);
}

/// <summary>All SQL for the items table. Every value from the user goes in as a parameter.</summary>
public class ItemRepository
{
    /// <summary>The item columns, in the order Read expects them. Other repositories can add columns after these.</summary>
    internal const string Columns =
        "i.id, i.code, i.reporter_id, u.full_name, i.category_id, c.name, c.icon, i.location_id, l.name, " +
        "i.kind, i.title, i.description, i.location_detail, i.event_date, i.held_at_id, h.name, i.status, " +
        "i.created_at, i.updated_at, " +
        "(SELECT p.id FROM item_photos p WHERE p.item_id = i.id ORDER BY p.sort_order, p.id LIMIT 1), " +
        "(SELECT count(*) FROM item_photos p WHERE p.item_id = i.id) ";

    internal const string From =
        "FROM items i " +
        "JOIN users u ON u.id = i.reporter_id " +
        "JOIN categories c ON c.id = i.category_id " +
        "JOIN locations l ON l.id = i.location_id " +
        "LEFT JOIN locations h ON h.id = i.held_at_id ";

    private const string Select = "SELECT " + Columns + From;

    private readonly NpgsqlDataSource _db;

    public ItemRepository(NpgsqlDataSource db)
    {
        _db = db;
    }

    private static string Where(ItemFilter f, NpgsqlCommand cmd, bool withKind = true)
    {
        var w = new StringBuilder("WHERE 1 = 1 ");
        if (!string.IsNullOrEmpty(f.Status))
        {
            w.Append("AND i.status = @status ");
            cmd.Parameters.AddWithValue("status", f.Status);
        }
        else if (!f.IncludeClosed)
        {
            w.Append("AND i.status <> 'closed' ");
        }
        if (withKind && !string.IsNullOrEmpty(f.Kind))
        {
            w.Append("AND i.kind = @kind ");
            cmd.Parameters.AddWithValue("kind", f.Kind);
        }
        if (f.CategoryId.HasValue)
        {
            w.Append("AND i.category_id = @cat ");
            cmd.Parameters.AddWithValue("cat", f.CategoryId.Value);
        }
        if (f.LocationId.HasValue)
        {
            w.Append("AND i.location_id = @loc ");
            cmd.Parameters.AddWithValue("loc", f.LocationId.Value);
        }
        if (f.ReporterId.HasValue)
        {
            w.Append("AND i.reporter_id = @rep ");
            cmd.Parameters.AddWithValue("rep", f.ReporterId.Value);
        }
        if (!string.IsNullOrWhiteSpace(f.Q))
        {
            w.Append("AND (i.title ILIKE @q OR i.description ILIKE @q OR i.code ILIKE @q OR i.location_detail ILIKE @q) ");
            // Escape the LIKE wildcards so a search for "%" or "_" is taken literally.
            var q = f.Q.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
            cmd.Parameters.AddWithValue("q", "%" + q + "%");
        }
        return w.ToString();
    }

    public async Task<List<Item>> SearchAsync(ItemFilter f, int limit, int offset)
    {
        await using var cmd = _db.CreateCommand();
        cmd.CommandText = Select + Where(f, cmd) +
            "ORDER BY CASE i.status WHEN 'open' THEN 0 WHEN 'claimed' THEN 1 ELSE 2 END, i.created_at DESC, i.id DESC " +
            "LIMIT @limit OFFSET @offset";
        cmd.Parameters.AddWithValue("limit", limit);
        cmd.Parameters.AddWithValue("offset", offset);
        return await ListAsync(cmd);
    }

    public async Task<long> CountAsync(ItemFilter f)
    {
        await using var cmd = _db.CreateCommand();
        cmd.CommandText = "SELECT count(*) FROM items i " + Where(f, cmd);
        return (long)(await cmd.ExecuteScalarAsync())!;
    }

    /// <summary>Counts for the All / Lost / Found switch, with every other filter applied.</summary>
    public async Task<(long All, long Lost, long Found)> CountByKindAsync(ItemFilter f)
    {
        await using var cmd = _db.CreateCommand();
        cmd.CommandText = "SELECT count(*) FILTER (WHERE i.kind = 'lost'), count(*) FILTER (WHERE i.kind = 'found') FROM items i " + Where(f, cmd, withKind: false);
        await using var r = await cmd.ExecuteReaderAsync();
        await r.ReadAsync();
        var lost = r.GetInt64(0);
        var found = r.GetInt64(1);
        return (lost + found, lost, found);
    }

    public async Task<Item?> FindByIdAsync(int id)
    {
        await using var cmd = _db.CreateCommand(Select + "WHERE i.id = @id");
        cmd.Parameters.AddWithValue("id", id);
        return (await ListAsync(cmd)).FirstOrDefault();
    }

    /// <summary>Inserts the report, gives it a code like KTM-0412 and stores its photos, all in one transaction.</summary>
    public async Task<int> CreateAsync(Item it, IReadOnlyCollection<UploadedPhoto> photos)
    {
        await using var conn = await _db.OpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();
        await using var cmd = new NpgsqlCommand(
            "INSERT INTO items (reporter_id, category_id, location_id, kind, title, description, location_detail, event_date, held_at_id) " +
            "VALUES (@rep, @cat, @loc, @kind, @title, @desc, @detail, @date, @held) RETURNING id", conn, tx);
        cmd.Parameters.AddWithValue("rep", it.ReporterId);
        cmd.Parameters.AddWithValue("kind", it.Kind);
        AddEditable(cmd, it);
        var id = (int)(await cmd.ExecuteScalarAsync())!;
        await using var code = new NpgsqlCommand("UPDATE items SET code = @code WHERE id = @id", conn, tx);
        code.Parameters.AddWithValue("code", $"KTM-{id:D4}");
        code.Parameters.AddWithValue("id", id);
        await code.ExecuteNonQueryAsync();
        await PhotoRepository.AddAsync(conn, tx, id, photos);
        await tx.CommitAsync();
        return id;
    }

    public async Task UpdateAsync(Item it)
    {
        await using var cmd = _db.CreateCommand(
            "UPDATE items SET category_id = @cat, location_id = @loc, title = @title, description = @desc, " +
            "location_detail = @detail, event_date = @date, held_at_id = @held, updated_at = now() WHERE id = @id");
        AddEditable(cmd, it);
        cmd.Parameters.AddWithValue("id", it.Id);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task UpdateStatusAsync(int id, string status)
    {
        await using var cmd = _db.CreateCommand("UPDATE items SET status = @status, updated_at = now() WHERE id = @id");
        cmd.Parameters.AddWithValue("status", status);
        cmd.Parameters.AddWithValue("id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    public static async Task UpdateStatusAsync(Tx t, int id, string status)
    {
        await using var cmd = t.Command("UPDATE items SET status = @status, updated_at = now() WHERE id = @id");
        cmd.Parameters.AddWithValue("status", status);
        cmd.Parameters.AddWithValue("id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>Photos, claims, comments, watchlist entries and notifications go with it (ON DELETE CASCADE).</summary>
    public async Task DeleteAsync(int id)
    {
        await using var cmd = _db.CreateCommand("DELETE FROM items WHERE id = @id");
        cmd.Parameters.AddWithValue("id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<long> CountReturnedSinceAsync(DateOnly since)
    {
        await using var cmd = _db.CreateCommand("SELECT count(*) FROM items WHERE status = 'returned' AND updated_at >= @since");
        cmd.Parameters.AddWithValue("since", since.ToDateTime(TimeOnly.MinValue));
        return (long)(await cmd.ExecuteScalarAsync())!;
    }

    /// <summary>Desk ledger: how many items have each status. Every status is present, even with 0.</summary>
    public async Task<Dictionary<string, long>> CountByStatusAsync()
    {
        var map = new Dictionary<string, long> { ["open"] = 0, ["claimed"] = 0, ["returned"] = 0, ["closed"] = 0 };
        await using var cmd = _db.CreateCommand("SELECT status, count(*) FROM items GROUP BY status");
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync()) map[r.GetString(0)] = r.GetInt64(1);
        return map;
    }

    /// <summary>Open items by kind, for the ledger summary.</summary>
    public async Task<(long Lost, long Found)> CountOpenByKindAsync()
    {
        await using var cmd = _db.CreateCommand(
            "SELECT count(*) FILTER (WHERE kind = 'lost'), count(*) FILTER (WHERE kind = 'found') FROM items WHERE status = 'open'");
        await using var r = await cmd.ExecuteReaderAsync();
        await r.ReadAsync();
        return (r.GetInt64(0), r.GetInt64(1));
    }

    /// <summary>The newest reports of any status.</summary>
    public async Task<List<Item>> NewestAsync(int limit)
    {
        await using var cmd = _db.CreateCommand(Select + "ORDER BY i.created_at DESC, i.id DESC LIMIT @limit");
        cmd.Parameters.AddWithValue("limit", limit);
        return await ListAsync(cmd);
    }

    private static void AddEditable(NpgsqlCommand cmd, Item it)
    {
        cmd.Parameters.AddWithValue("cat", it.CategoryId);
        cmd.Parameters.AddWithValue("loc", it.LocationId);
        cmd.Parameters.AddWithValue("title", it.Title);
        cmd.Parameters.AddWithValue("desc", (object?)it.Description ?? DBNull.Value);
        cmd.Parameters.AddWithValue("detail", (object?)it.LocationDetail ?? DBNull.Value);
        cmd.Parameters.AddWithValue("date", it.EventDate);
        cmd.Parameters.AddWithValue("held", (object?)it.HeldAtId ?? DBNull.Value);
    }

    private static async Task<List<Item>> ListAsync(NpgsqlCommand cmd)
    {
        var list = new List<Item>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync()) list.Add(Read(r));
        return list;
    }

    /// <summary>Reads the first 21 columns of a row selected with Columns.</summary>
    internal static Item Read(NpgsqlDataReader r) =>
        new()
        {
            Id = r.GetInt32(0),
            Code = r.IsDBNull(1) ? "" : r.GetString(1),
            ReporterId = r.GetInt32(2),
            ReporterName = r.GetString(3),
            CategoryId = r.GetInt32(4),
            CategoryName = r.GetString(5),
            CategoryIcon = r.GetString(6),
            LocationId = r.GetInt32(7),
            LocationName = r.GetString(8),
            Kind = r.GetString(9),
            Title = r.GetString(10),
            Description = r.IsDBNull(11) ? null : r.GetString(11),
            LocationDetail = r.IsDBNull(12) ? null : r.GetString(12),
            EventDate = r.GetFieldValue<DateOnly>(13),
            HeldAtId = r.IsDBNull(14) ? null : r.GetInt32(14),
            HeldAtName = r.IsDBNull(15) ? null : r.GetString(15),
            Status = r.GetString(16),
            CreatedAt = r.GetDateTime(17),
            UpdatedAt = r.GetDateTime(18),
            CoverPhotoId = r.IsDBNull(19) ? null : r.GetInt32(19),
            PhotoCount = (int)r.GetInt64(20),
        };
}
