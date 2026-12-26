using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

[Serializable]
public class Goods
{
    public int id, limit; public string title, icon;
}
[Serializable]
public class DropRule
{
    public bool ranged; public int id, low, high; public float chance;
}
[Serializable]
public class Catalog
{
    public Goods[] items;
    public DropRule[] drops;
    public Goods Find(int id)
    {
        foreach (var g in items)
            if (g.id == id)
                return g;
        return null;
    }
}

public sealed class Pack : IDisposable
{
    [DllImport("winsqlite3", CharSet = CharSet.Unicode, ExactSpelling = true)] static extern int sqlite3_open16(string file, out IntPtr db);
    [DllImport("winsqlite3")] static extern int sqlite3_close(IntPtr db);
    [DllImport("winsqlite3")] static extern int sqlite3_exec(IntPtr db, string sql, Reader read, IntPtr data, IntPtr error);
    delegate int Reader(IntPtr data, int count, IntPtr values, IntPtr names);
    IntPtr db;
    [Serializable]
    public struct Slot
    {
        public int id, qty;
    }
    public Slot[] slots = new Slot[30];
    public readonly Catalog catalog = JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("Loot").text);
    public int Used
    {
        get
        {
            int n = 0;
            foreach (var slot in slots)
                if (slot.qty > 0)
                    n++;
            return n;
        }
    }
    public Pack(string file)
    {
        string path = file == null ? ":memory:" : Path.Combine(Application.persistentDataPath, file + ".db");
        Check(sqlite3_open16(path, out db));
        Run("CREATE TABLE IF NOT EXISTS bag(slot INTEGER PRIMARY KEY CHECK(slot BETWEEN 0 AND 29), item INTEGER NOT NULL, qty INTEGER CHECK(qty>0));");
        Run("SELECT slot,item,qty FROM bag", Read);
        Debug.Log($"Loaded {path} {JsonUtility.ToJson(new Snapshot { rows = slots })}");
    }
    [Serializable]
    class Snapshot
    {
        public Slot[] rows;
    }
    int Read(IntPtr data, int count, IntPtr values, IntPtr names)
    {
        bool Parse(int index, out int value) => int.TryParse(Marshal.PtrToStringAnsi(Marshal.ReadIntPtr(values, index * IntPtr.Size)), out value);
        if (!Parse(0, out int i) || !Parse(1, out int id) || !Parse(2, out int q) || i < 0 || i >= 30 || q <= 0 || catalog.Find(id) == null)
            return 1;
        slots[i] = new Slot { id = id, qty = q };
        return 0;
    }
    static void Check(int result)
    {
        if (result != 0)
            throw new IOException("SQLite " + result);
    }
    void Run(string sql, Reader read = null) => Check(sqlite3_exec(db, sql, read, IntPtr.Zero, IntPtr.Zero));
    // Publish only after commit. A failed write leaves the pickup untouched.
    public int Add(Goods item, int amount)
    {
        var copy = (Slot[])slots.Clone();
        int left = amount;
        for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i < copy.Length && left > 0; i++)
            {
                if (copy[i].id != (pass == 0 ? item.id : 0))
                    continue;
                int take = Mathf.Clamp(item.limit - copy[i].qty, 0, left);
                if (take == 0)
                    continue;
                copy[i].id = item.id;
                copy[i].qty += take;
                left -= take;
            }
        if (left == amount)
            return left;
        var sql = new StringBuilder("BEGIN IMMEDIATE;DELETE FROM bag;");
        for (int i = 0; i < copy.Length; i++)
            if (copy[i].qty > 0)
                sql.Append($"INSERT INTO bag VALUES({i},{copy[i].id},{copy[i].qty});");
        try
        {
            Run(sql.Append("COMMIT;").ToString());
        }
        catch { sqlite3_exec(db, "ROLLBACK;", null, IntPtr.Zero, IntPtr.Zero); throw; }
        slots = copy;
        return left;
    }
    public void Dispose()
    {
        if (db != IntPtr.Zero)
            sqlite3_close(db);
        db = IntPtr.Zero;
    }
}
