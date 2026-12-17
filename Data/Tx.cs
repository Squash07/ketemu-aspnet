using Npgsql;

namespace Ketemu.Data;

/// <summary>
/// An open connection with a transaction. Changes that touch several rows (for example approving a claim)
/// run all their commands through one Tx, so they are saved together or not at all.
/// </summary>
public sealed class Tx
{
    private Tx(NpgsqlConnection conn, NpgsqlTransaction trans)
    {
        Conn = conn;
        Trans = trans;
    }

    public NpgsqlConnection Conn { get; }
    public NpgsqlTransaction Trans { get; }

    public NpgsqlCommand Command(string sql) => new(sql, Conn, Trans);

    public static async Task<T> RunAsync<T>(NpgsqlDataSource db, Func<Tx, Task<T>> work)
    {
        await using var conn = await db.OpenConnectionAsync();
        await using var trans = await conn.BeginTransactionAsync();
        var result = await work(new Tx(conn, trans));
        await trans.CommitAsync();
        return result;
    }

    public static Task RunAsync(NpgsqlDataSource db, Func<Tx, Task> work) =>
        RunAsync(db, async t => { await work(t); return true; });
}
