using System;
using System.Collections.Generic;
using System.IO;
using AuroraWallpaper.Models;
using Microsoft.Data.Sqlite;

namespace AuroraWallpaper.Data;

public sealed class WallpaperDatabase
{
    private readonly string _connectionString;

    public string DatabasePath { get; }

    public WallpaperDatabase()
    {
        string appDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AuroraWallpaper");
        Directory.CreateDirectory(appDir);
        DatabasePath = Path.Combine(appDir, "aurora.db");
        _connectionString = $"Data Source={DatabasePath}";
        InitializeSchema();
    }

    private void InitializeSchema()
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS wallpapers (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                title TEXT NOT NULL,
                file_path TEXT NOT NULL UNIQUE,
                media_type INTEGER NOT NULL,
                category TEXT NOT NULL DEFAULT '默认',
                is_favorite INTEGER NOT NULL DEFAULT 0,
                width INTEGER NOT NULL DEFAULT 0,
                height INTEGER NOT NULL DEFAULT 0,
                file_size INTEGER NOT NULL DEFAULT 0,
                thumbnail_path TEXT NOT NULL DEFAULT '',
                added_at TEXT NOT NULL
            );
            CREATE INDEX IF NOT EXISTS idx_wallpapers_category ON wallpapers(category);
            CREATE INDEX IF NOT EXISTS idx_wallpapers_favorite ON wallpapers(is_favorite);
            ";
        cmd.ExecuteNonQuery();
    }

    public List<WallpaperItem> GetAll()
    {
        var list = new List<WallpaperItem>();
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT id, title, file_path, media_type, category, is_favorite, width, height, file_size, thumbnail_path, added_at
            FROM wallpapers
            ORDER BY id DESC
            ";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new WallpaperItem
            {
                Id = reader.GetInt64(0),
                Title = reader.GetString(1),
                FilePath = reader.GetString(2),
                MediaType = (WallpaperMediaType)reader.GetInt32(3),
                Category = reader.GetString(4),
                IsFavorite = reader.GetInt32(5) == 1,
                Width = reader.GetInt32(6),
                Height = reader.GetInt32(7),
                FileSizeBytes = reader.GetInt64(8),
                ThumbnailPath = reader.GetString(9),
                AddedAt = DateTime.TryParse(reader.GetString(10), out var dt) ? dt : DateTime.Now
            });
        }
        return list;
    }

    public long Upsert(WallpaperItem item)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO wallpapers (title, file_path, media_type, category, is_favorite, width, height, file_size, thumbnail_path, added_at)
            VALUES ($title, $path, $type, $cat, $fav, $w, $h, $size, $thumb, $added)
            ON CONFLICT(file_path) DO UPDATE SET
                title = excluded.title,
                thumbnail_path = CASE WHEN excluded.thumbnail_path <> '' THEN excluded.thumbnail_path ELSE wallpapers.thumbnail_path END;
            SELECT id FROM wallpapers WHERE file_path = $path;
            ";
        cmd.Parameters.AddWithValue("$title", item.Title);
        cmd.Parameters.AddWithValue("$path", item.FilePath);
        cmd.Parameters.AddWithValue("$type", (int)item.MediaType);
        cmd.Parameters.AddWithValue("$cat", item.Category);
        cmd.Parameters.AddWithValue("$fav", item.IsFavorite ? 1 : 0);
        cmd.Parameters.AddWithValue("$w", item.Width);
        cmd.Parameters.AddWithValue("$h", item.Height);
        cmd.Parameters.AddWithValue("$size", item.FileSizeBytes);
        cmd.Parameters.AddWithValue("$thumb", item.ThumbnailPath);
        cmd.Parameters.AddWithValue("$added", item.AddedAt.ToString("O"));

        var result = cmd.ExecuteScalar();
        item.Id = Convert.ToInt64(result);
        return item.Id;
    }

    public void UpdateFavorite(long id, bool isFavorite)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE wallpapers SET is_favorite = $fav WHERE id = $id";
        cmd.Parameters.AddWithValue("$fav", isFavorite ? 1 : 0);
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public void UpdateCategory(long id, string category)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE wallpapers SET category = $cat WHERE id = $id";
        cmd.Parameters.AddWithValue("$cat", category);
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public void Delete(long id)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM wallpapers WHERE id = $id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public void ClearAll()
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM wallpapers";
        cmd.ExecuteNonQuery();
    }
}
