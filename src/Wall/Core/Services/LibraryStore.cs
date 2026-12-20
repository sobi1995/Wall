using System.Text.Json;
using Microsoft.Data.Sqlite;
using Wall.Core.Models;

namespace Wall.Core.Services;

public sealed class LibraryStore : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly SqliteConnection _db;
    private readonly LogService _log;
    private readonly object _gate = new();

    public LibraryStore(LogService log)
    {
        _log = log;
        AppPaths.EnsureCreated();
        _db = new SqliteConnection($"Data Source={AppPaths.DatabaseFile}");
        _db.Open();
        Initialize();
    }

    public void UpsertWallpaper(WallpaperItem item)
    {
        lock (_gate)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText =
                """
                INSERT INTO wallpapers(id, json, provider, category, width, height, updated_at)
                VALUES ($id, $json, $provider, $category, $width, $height, $updated)
                ON CONFLICT(id) DO UPDATE SET
                    json = excluded.json,
                    provider = excluded.provider,
                    category = excluded.category,
                    width = excluded.width,
                    height = excluded.height,
                    updated_at = excluded.updated_at;
                """;
            cmd.Parameters.AddWithValue("$id", item.Id);
            cmd.Parameters.AddWithValue("$json", JsonSerializer.Serialize(item, JsonOptions));
            cmd.Parameters.AddWithValue("$provider", item.ProviderId);
            cmd.Parameters.AddWithValue("$category", item.CategoryId);
            cmd.Parameters.AddWithValue("$width", item.Width);
            cmd.Parameters.AddWithValue("$height", item.Height);
            cmd.Parameters.AddWithValue("$updated", DateTimeOffset.UtcNow.ToString("O"));
            cmd.ExecuteNonQuery();
        }
    }

    public WallpaperItem? GetWallpaper(string id)
    {
        lock (_gate)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText = "SELECT json FROM wallpapers WHERE id = $id";
            cmd.Parameters.AddWithValue("$id", id);
            var json = cmd.ExecuteScalar() as string;
            return json is null ? null : JsonSerializer.Deserialize<WallpaperItem>(json, JsonOptions);
        }
    }

    public IReadOnlyList<WallpaperItem> GetCachedByCategories(IEnumerable<string> categoryIds, int take = 80)
    {
        var ids = categoryIds.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
        lock (_gate)
        {
            using var cmd = _db.CreateCommand();
            if (ids.Count == 0)
            {
                cmd.CommandText = "SELECT json FROM wallpapers ORDER BY updated_at DESC LIMIT $take";
            }
            else
            {
                var names = ids.Select((_, i) => $"$c{i}").ToArray();
                cmd.CommandText = $"SELECT json FROM wallpapers WHERE category IN ({string.Join(",", names)}) ORDER BY updated_at DESC LIMIT $take";
                for (var i = 0; i < ids.Count; i++)
                    cmd.Parameters.AddWithValue(names[i], ids[i]);
            }

            cmd.Parameters.AddWithValue("$take", take);
            return ReadItems(cmd);
        }
    }

    public void SetFavorite(string id, bool favorite)
    {
        lock (_gate)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText = favorite
                ? "INSERT OR IGNORE INTO favorites(wallpaper_id, created_at) VALUES ($id, $at)"
                : "DELETE FROM favorites WHERE wallpaper_id = $id";
            cmd.Parameters.AddWithValue("$id", id);
            cmd.Parameters.AddWithValue("$at", DateTimeOffset.UtcNow.ToString("O"));
            cmd.ExecuteNonQuery();
        }
    }

    public bool IsFavorite(string id)
    {
        lock (_gate)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText = "SELECT 1 FROM favorites WHERE wallpaper_id = $id";
            cmd.Parameters.AddWithValue("$id", id);
            return cmd.ExecuteScalar() is not null;
        }
    }

    public IReadOnlyList<WallpaperItem> GetFavorites()
    {
        lock (_gate)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText =
                """
                SELECT w.json FROM favorites f
                JOIN wallpapers w ON w.id = f.wallpaper_id
                ORDER BY f.created_at DESC
                """;
            return ReadItems(cmd);
        }
    }

    public void AddHistory(WallpaperItem item, string? monitorId)
    {
        UpsertWallpaper(item);
        lock (_gate)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText = "INSERT INTO history(wallpaper_id, monitor_id, applied_at) VALUES ($id, $monitor, $at)";
            cmd.Parameters.AddWithValue("$id", item.Id);
            cmd.Parameters.AddWithValue("$monitor", (object?)monitorId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$at", DateTimeOffset.UtcNow.ToString("O"));
            cmd.ExecuteNonQuery();
            IncrementStatUnlocked("changes");

            using var trim = _db.CreateCommand();
            trim.CommandText = "DELETE FROM history WHERE id NOT IN (SELECT id FROM history ORDER BY id DESC LIMIT 300)";
            trim.ExecuteNonQuery();
        }
    }

    public IReadOnlyList<WallpaperItem> GetHistory(int take = 80)
    {
        lock (_gate)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText =
                """
                SELECT w.json FROM history h
                JOIN wallpapers w ON w.id = h.wallpaper_id
                GROUP BY h.wallpaper_id
                ORDER BY MAX(h.id) DESC
                LIMIT $take
                """;
            cmd.Parameters.AddWithValue("$take", take);
            return ReadItems(cmd);
        }
    }

    public WallpaperItem? GetPreviousHistory(string? currentId)
    {
        var history = GetHistory(20);
        if (history.Count == 0)
            return null;
        if (string.IsNullOrWhiteSpace(currentId))
            return history[0];
        return history.SkipWhile(x => x.Id == currentId).Skip(history[0].Id == currentId ? 0 : 0)
            .FirstOrDefault(x => x.Id != currentId) ?? history.FirstOrDefault(x => x.Id != currentId);
    }

    public void RecordDownload(WallpaperItem item, string path, long bytes)
    {
        UpsertWallpaper(item);
        lock (_gate)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText =
                """
                INSERT INTO downloads(wallpaper_id, path, bytes, downloaded_at)
                VALUES ($id, $path, $bytes, $at)
                ON CONFLICT(wallpaper_id) DO UPDATE SET path = excluded.path, bytes = excluded.bytes, downloaded_at = excluded.downloaded_at
                """;
            cmd.Parameters.AddWithValue("$id", item.Id);
            cmd.Parameters.AddWithValue("$path", path);
            cmd.Parameters.AddWithValue("$bytes", bytes);
            cmd.Parameters.AddWithValue("$at", DateTimeOffset.UtcNow.ToString("O"));
            cmd.ExecuteNonQuery();
        }
    }

    public string? GetDownloadPath(string wallpaperId)
    {
        lock (_gate)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText = "SELECT path FROM downloads WHERE wallpaper_id = $id";
            cmd.Parameters.AddWithValue("$id", wallpaperId);
            return cmd.ExecuteScalar() as string;
        }
    }

    public IReadOnlyList<DownloadRecord> GetDownloads()
    {
        lock (_gate)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText =
                """
                SELECT d.wallpaper_id, d.path, d.bytes, d.downloaded_at, w.json
                FROM downloads d
                LEFT JOIN wallpapers w ON w.id = d.wallpaper_id
                ORDER BY d.downloaded_at DESC
                """;
            using var reader = cmd.ExecuteReader();
            var list = new List<DownloadRecord>();
            while (reader.Read())
            {
                var json = reader.IsDBNull(4) ? null : reader.GetString(4);
                list.Add(new DownloadRecord
                {
                    WallpaperId = reader.GetString(0),
                    Path = reader.GetString(1),
                    Bytes = reader.GetInt64(2),
                    DownloadedAt = DateTimeOffset.Parse(reader.GetString(3)),
                    Item = json is null ? null : JsonSerializer.Deserialize<WallpaperItem>(json, JsonOptions)
                });
            }
            return list;
        }
    }

    public void RemoveDownload(string wallpaperId)
    {
        lock (_gate)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText = "DELETE FROM downloads WHERE wallpaper_id = $id";
            cmd.Parameters.AddWithValue("$id", wallpaperId);
            cmd.ExecuteNonQuery();
        }
    }

    public long GetDownloadBytes()
    {
        lock (_gate)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText = "SELECT COALESCE(SUM(bytes), 0) FROM downloads";
            return Convert.ToInt64(cmd.ExecuteScalar());
        }
    }

    public string CreateCollection(string name)
    {
        var id = Guid.NewGuid().ToString("N");
        lock (_gate)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText = "INSERT INTO collections(id, name, created_at) VALUES ($id, $name, $at)";
            cmd.Parameters.AddWithValue("$id", id);
            cmd.Parameters.AddWithValue("$name", name);
            cmd.Parameters.AddWithValue("$at", DateTimeOffset.UtcNow.ToString("O"));
            cmd.ExecuteNonQuery();
        }
        return id;
    }

    public void RenameCollection(string id, string name)
    {
        lock (_gate)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText = "UPDATE collections SET name = $name WHERE id = $id";
            cmd.Parameters.AddWithValue("$id", id);
            cmd.Parameters.AddWithValue("$name", name);
            cmd.ExecuteNonQuery();
        }
    }

    public void DeleteCollection(string id)
    {
        lock (_gate)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText = "DELETE FROM collection_items WHERE collection_id = $id; DELETE FROM collections WHERE id = $id;";
            cmd.Parameters.AddWithValue("$id", id);
            cmd.ExecuteNonQuery();
        }
    }

    public IReadOnlyList<WallpaperCollection> GetCollections()
    {
        lock (_gate)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText =
                """
                SELECT c.id, c.name, COUNT(i.wallpaper_id)
                FROM collections c
                LEFT JOIN collection_items i ON i.collection_id = c.id
                GROUP BY c.id, c.name
                ORDER BY c.created_at DESC
                """;
            using var reader = cmd.ExecuteReader();
            var list = new List<WallpaperCollection>();
            while (reader.Read())
            {
                list.Add(new WallpaperCollection
                {
                    Id = reader.GetString(0),
                    Name = reader.GetString(1),
                    Count = reader.GetInt32(2)
                });
            }
            return list;
        }
    }

    public void AddToCollection(string collectionId, string wallpaperId)
    {
        lock (_gate)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText = "INSERT OR IGNORE INTO collection_items(collection_id, wallpaper_id) VALUES ($c, $w)";
            cmd.Parameters.AddWithValue("$c", collectionId);
            cmd.Parameters.AddWithValue("$w", wallpaperId);
            cmd.ExecuteNonQuery();
        }
    }

    public IReadOnlyList<WallpaperItem> GetCollectionItems(string collectionId)
    {
        lock (_gate)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText =
                """
                SELECT w.json FROM collection_items i
                JOIN wallpapers w ON w.id = i.wallpaper_id
                WHERE i.collection_id = $id
                """;
            cmd.Parameters.AddWithValue("$id", collectionId);
            return ReadItems(cmd);
        }
    }

    public void AddBandwidth(long bytes)
    {
        var day = DateTime.UtcNow.ToString("yyyy-MM-dd");
        lock (_gate)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText =
                """
                INSERT INTO bandwidth(day, bytes) VALUES ($day, $bytes)
                ON CONFLICT(day) DO UPDATE SET bytes = bytes + excluded.bytes
                """;
            cmd.Parameters.AddWithValue("$day", day);
            cmd.Parameters.AddWithValue("$bytes", bytes);
            cmd.ExecuteNonQuery();
        }
    }

    public long GetTodayBandwidth()
    {
        var day = DateTime.UtcNow.ToString("yyyy-MM-dd");
        lock (_gate)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText = "SELECT COALESCE(bytes, 0) FROM bandwidth WHERE day = $day";
            cmd.Parameters.AddWithValue("$day", day);
            var value = cmd.ExecuteScalar();
            return value is null or DBNull ? 0 : Convert.ToInt64(value);
        }
    }

    public HashSet<string> GetAppliedWallpaperIds()
    {
        lock (_gate)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText = "SELECT DISTINCT wallpaper_id FROM history";
            using var reader = cmd.ExecuteReader();
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            while (reader.Read())
                set.Add(reader.GetString(0));
            return set;
        }
    }

    public int GetChangeCount()
    {
        lock (_gate)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText = "SELECT COALESCE(value, 0) FROM stats WHERE key = 'changes'";
            var stored = cmd.ExecuteScalar();
            if (stored is not null and not DBNull)
                return Convert.ToInt32(stored);

            using var count = _db.CreateCommand();
            count.CommandText = "SELECT COUNT(*) FROM history";
            return Convert.ToInt32(count.ExecuteScalar());
        }
    }

    public int GetFavoriteCount()
    {
        lock (_gate)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM favorites";
            return Convert.ToInt32(cmd.ExecuteScalar());
        }
    }

    public IReadOnlyList<(WallpaperItem Item, int Count)> GetTopApplied(int take = 6)
    {
        lock (_gate)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText =
                """
                SELECT w.json, COUNT(*) AS uses
                FROM history h
                JOIN wallpapers w ON w.id = h.wallpaper_id
                GROUP BY h.wallpaper_id
                ORDER BY uses DESC, MAX(h.id) DESC
                LIMIT $take
                """;
            cmd.Parameters.AddWithValue("$take", take);
            using var reader = cmd.ExecuteReader();
            var list = new List<(WallpaperItem, int)>();
            while (reader.Read())
            {
                var item = JsonSerializer.Deserialize<WallpaperItem>(reader.GetString(0), JsonOptions);
                if (item is not null)
                    list.Add((item, reader.GetInt32(1)));
            }
            return list;
        }
    }

    public IReadOnlyList<(string CategoryId, int Count)> GetHistoryByCategory(int take = 8)
    {
        lock (_gate)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText =
                """
                SELECT COALESCE(w.category, ''), COUNT(*) AS uses
                FROM history h
                JOIN wallpapers w ON w.id = h.wallpaper_id
                GROUP BY w.category
                ORDER BY uses DESC
                LIMIT $take
                """;
            cmd.Parameters.AddWithValue("$take", take);
            using var reader = cmd.ExecuteReader();
            var list = new List<(string, int)>();
            while (reader.Read())
                list.Add((reader.GetString(0), reader.GetInt32(1)));
            return list;
        }
    }

    public void Dispose() => _db.Dispose();

    private void Initialize()
    {
        using var cmd = _db.CreateCommand();
        cmd.CommandText =
            """
            PRAGMA journal_mode=WAL;
            CREATE TABLE IF NOT EXISTS wallpapers(
                id TEXT PRIMARY KEY,
                json TEXT NOT NULL,
                provider TEXT,
                category TEXT,
                width INTEGER,
                height INTEGER,
                updated_at TEXT
            );
            CREATE TABLE IF NOT EXISTS favorites(
                wallpaper_id TEXT PRIMARY KEY,
                created_at TEXT
            );
            CREATE TABLE IF NOT EXISTS history(
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                wallpaper_id TEXT NOT NULL,
                monitor_id TEXT,
                applied_at TEXT
            );
            CREATE TABLE IF NOT EXISTS downloads(
                wallpaper_id TEXT PRIMARY KEY,
                path TEXT NOT NULL,
                bytes INTEGER NOT NULL,
                downloaded_at TEXT
            );
            CREATE TABLE IF NOT EXISTS collections(
                id TEXT PRIMARY KEY,
                name TEXT NOT NULL,
                created_at TEXT
            );
            CREATE TABLE IF NOT EXISTS collection_items(
                collection_id TEXT NOT NULL,
                wallpaper_id TEXT NOT NULL,
                PRIMARY KEY(collection_id, wallpaper_id)
            );
            CREATE TABLE IF NOT EXISTS bandwidth(
                day TEXT PRIMARY KEY,
                bytes INTEGER NOT NULL
            );
            CREATE TABLE IF NOT EXISTS stats(
                key TEXT PRIMARY KEY,
                value INTEGER NOT NULL
            );
            """;
        cmd.ExecuteNonQuery();
        SeedChangeCount();
        _log.Info("Library database ready");
    }

    private void SeedChangeCount()
    {
        lock (_gate)
        {
            using var exists = _db.CreateCommand();
            exists.CommandText = "SELECT 1 FROM stats WHERE key = 'changes'";
            if (exists.ExecuteScalar() is not null)
                return;

            using var count = _db.CreateCommand();
            count.CommandText = "SELECT COUNT(*) FROM history";
            var value = Convert.ToInt32(count.ExecuteScalar());
            using var insert = _db.CreateCommand();
            insert.CommandText = "INSERT INTO stats(key, value) VALUES ('changes', $value)";
            insert.Parameters.AddWithValue("$value", value);
            insert.ExecuteNonQuery();
        }
    }

    private void IncrementStatUnlocked(string key)
    {
        using var cmd = _db.CreateCommand();
        cmd.CommandText =
            """
            INSERT INTO stats(key, value) VALUES ($key, 1)
            ON CONFLICT(key) DO UPDATE SET value = value + 1
            """;
        cmd.Parameters.AddWithValue("$key", key);
        cmd.ExecuteNonQuery();
    }

    private static List<WallpaperItem> ReadItems(SqliteCommand cmd)
    {
        using var reader = cmd.ExecuteReader();
        var list = new List<WallpaperItem>();
        while (reader.Read())
        {
            var json = reader.GetString(0);
            var item = JsonSerializer.Deserialize<WallpaperItem>(json, JsonOptions);
            if (item is not null)
                list.Add(item);
        }
        return list;
    }
}

public sealed class DownloadRecord
{
    public string WallpaperId { get; set; } = "";
    public string Path { get; set; } = "";
    public long Bytes { get; set; }
    public DateTimeOffset DownloadedAt { get; set; }
    public WallpaperItem? Item { get; set; }
}

public sealed class WallpaperCollection
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public int Count { get; set; }
}
