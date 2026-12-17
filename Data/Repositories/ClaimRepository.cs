using Ketemu.Models;
using Npgsql;

namespace Ketemu.Data.Repositories;

/// <summary>All SQL for the claims table. Writes that are part of a bigger change take a Tx.</summary>
public class ClaimRepository
{
    private const string Select =
        "SELECT cl.id, cl.item_id, i.code, i.title, i.status, i.reporter_id, f.full_name, f.email, f.phone, h.name, " +
        "cl.claimant_id, u.full_name, u.email, u.phone, cl.proof, cl.meet_location_id, m.name, cl.status, " +
        "cl.created_at, cl.decided_at, " +
        "(SELECT count(*) FROM claims c2 WHERE c2.item_id = cl.item_id AND c2.id <= cl.id) " +
        "FROM claims cl " +
        "JOIN items i ON i.id = cl.item_id " +
        "JOIN users f ON f.id = i.reporter_id " +
        "JOIN users u ON u.id = cl.claimant_id " +
        "LEFT JOIN locations m ON m.id = cl.meet_location_id " +
        "LEFT JOIN locations h ON h.id = i.held_at_id ";

    private readonly NpgsqlDataSource _db;

    public ClaimRepository(NpgsqlDataSource db)
    {
        _db = db;
    }

    public async Task<Claim?> FindByIdAsync(int id)
    {
        await using var cmd = _db.CreateCommand(Select + "WHERE cl.id = @id");
        cmd.Parameters.AddWithValue("id", id);
        return (await ListAsync(cmd)).FirstOrDefault();
    }

    /// <summary>A user's claims: approved first, then pending, then the rest, newest first.</summary>
    public async Task<List<Claim>> ListByClaimantAsync(int userId)
    {
        await using var cmd = _db.CreateCommand(Select + "WHERE cl.claimant_id = @u " +
            "ORDER BY CASE cl.status WHEN 'approved' THEN 0 WHEN 'pending' THEN 1 ELSE 2 END, cl.created_at DESC, cl.id DESC");
        cmd.Parameters.AddWithValue("u", userId);
        return await ListAsync(cmd);
    }

    public async Task<List<Claim>> ListByItemAsync(int itemId)
    {
        await using var cmd = _db.CreateCommand(Select + "WHERE cl.item_id = @item ORDER BY cl.id");
        cmd.Parameters.AddWithValue("item", itemId);
        return await ListAsync(cmd);
    }

    public async Task<long> CountPendingAsync()
    {
        await using var cmd = _db.CreateCommand("SELECT count(*) FROM claims WHERE status = 'pending'");
        return Convert.ToInt64(await cmd.ExecuteScalarAsync());
    }

    /// <summary>The user's pending or approved claim on the item, if any.</summary>
    public async Task<Claim?> ActiveForAsync(int itemId, int userId)
    {
        await using var cmd = _db.CreateCommand(Select + "WHERE cl.item_id = @item AND cl.claimant_id = @u AND cl.status IN ('pending','approved')");
        cmd.Parameters.AddWithValue("item", itemId);
        cmd.Parameters.AddWithValue("u", userId);
        return (await ListAsync(cmd)).FirstOrDefault();
    }

    public async Task<Claim?> ApprovedForAsync(int itemId)
    {
        await using var cmd = _db.CreateCommand(Select + "WHERE cl.item_id = @item AND cl.status = 'approved' ORDER BY cl.id DESC LIMIT 1");
        cmd.Parameters.AddWithValue("item", itemId);
        return (await ListAsync(cmd)).FirstOrDefault();
    }

    public static async Task<int> CreateAsync(Tx t, int itemId, int claimantId, string proof, int? meetLocationId)
    {
        await using var cmd = t.Command("INSERT INTO claims (item_id, claimant_id, proof, meet_location_id) VALUES (@item, @u, @proof, @meet) RETURNING id");
        cmd.Parameters.AddWithValue("item", itemId);
        cmd.Parameters.AddWithValue("u", claimantId);
        cmd.Parameters.AddWithValue("proof", proof);
        cmd.Parameters.AddWithValue("meet", (object?)meetLocationId ?? DBNull.Value);
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    /// <summary>Only changes a claim that is still pending. Returns false if it was decided in the meantime.</summary>
    public async Task<bool> UpdateProofAsync(int id, string proof, int? meetLocationId)
    {
        await using var cmd = _db.CreateCommand("UPDATE claims SET proof = @proof, meet_location_id = @meet WHERE id = @id AND status = 'pending'");
        cmd.Parameters.AddWithValue("proof", proof);
        cmd.Parameters.AddWithValue("meet", (object?)meetLocationId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("id", id);
        return await cmd.ExecuteNonQueryAsync() == 1;
    }

    /// <summary>Changes the status only if the claim still has one of the expected statuses. Returns false otherwise.</summary>
    public static async Task<bool> SetStatusAsync(Tx t, int id, string status, params string[] from)
    {
        await using var cmd = t.Command("UPDATE claims SET status = @status, decided_at = now() WHERE id = @id AND status = ANY(@from)");
        cmd.Parameters.AddWithValue("status", status);
        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("from", from);
        return await cmd.ExecuteNonQueryAsync() == 1;
    }

    /// <summary>Rejects every other pending claim on the item and returns the claimants who were affected.</summary>
    public static async Task<List<int>> RejectOthersAsync(Tx t, int itemId, int exceptClaimId)
    {
        await using var cmd = t.Command("UPDATE claims SET status = 'rejected', decided_at = now() " +
                                        "WHERE item_id = @item AND id <> @id AND status = 'pending' RETURNING claimant_id");
        cmd.Parameters.AddWithValue("item", itemId);
        cmd.Parameters.AddWithValue("id", exceptClaimId);
        var list = new List<int>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync()) list.Add(r.GetInt32(0));
        return list;
    }

    private static async Task<List<Claim>> ListAsync(NpgsqlCommand cmd)
    {
        var list = new List<Claim>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            list.Add(new Claim
            {
                Id = r.GetInt32(0),
                ItemId = r.GetInt32(1),
                ItemCode = r.IsDBNull(2) ? "" : r.GetString(2),
                ItemTitle = r.GetString(3),
                ItemStatus = r.GetString(4),
                FinderId = r.GetInt32(5),
                FinderName = r.GetString(6),
                FinderEmail = r.GetString(7),
                FinderPhone = r.IsDBNull(8) ? null : r.GetString(8),
                HeldAtName = r.IsDBNull(9) ? null : r.GetString(9),
                ClaimantId = r.GetInt32(10),
                ClaimantName = r.GetString(11),
                ClaimantEmail = r.GetString(12),
                ClaimantPhone = r.IsDBNull(13) ? null : r.GetString(13),
                Proof = r.GetString(14),
                MeetLocationId = r.IsDBNull(15) ? null : r.GetInt32(15),
                MeetLocationName = r.IsDBNull(16) ? null : r.GetString(16),
                Status = r.GetString(17),
                CreatedAt = r.GetDateTime(18),
                DecidedAt = r.IsDBNull(19) ? null : r.GetDateTime(19),
                Seq = (int)r.GetInt64(20),
            });
        }
        return list;
    }
}
