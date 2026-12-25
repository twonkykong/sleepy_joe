using System;
using System.Collections.Generic;
using UnityEngine;

public static class NightJournal
{
    [Serializable] public class Room
    {
        public string id, title;
        public int completed;
        public bool visible;
    }

    [Serializable] private class Archive
    {
        public List<Room> rooms = new List<Room>();
    }

    private const string Key = "sj.rooms.v1";
    private static Archive archive;
    public static Room Active { get; private set; }
    public static string Name => PlayerPrefs.GetString("sj.name", "");
    public static bool Hints => PlayerPrefs.GetInt("sj.hints", 1) != 0;
    public static IReadOnlyList<Room> Rooms
    {
        get
        {
            if (archive == null)
                archive = Read(Key) ?? Read(Key + ".backup") ?? new Archive();
            return archive.rooms;
        }
    }

    private static Archive Read(string key)
    {
        if (!PlayerPrefs.HasKey(key)) return null;
        try
        {
            var a = JsonUtility.FromJson<Archive>(PlayerPrefs.GetString(key));
            if (a?.rooms == null || a.rooms.Exists(r => r == null || string.IsNullOrWhiteSpace(r.title)
                || !Guid.TryParse(r.id, out _) || r.completed < 0)) return null;
            return a;
        }
        catch (ArgumentException) { return null; }
    }

    public static bool Create(string title, bool visible)
    {
        title = title.Trim();
        if (title.Length == 0 || title.Length > 28) return false;
        foreach (var room in Rooms)
            if (string.Equals(room.title, title, StringComparison.OrdinalIgnoreCase)) return false;
        Select(new Room { id = Guid.NewGuid().ToString("N"), title = title, visible = visible });
        return true;
    }

    public static void Select(Room room)
    {
        Active = room;
        if (room == null) return;
        archive.rooms.RemoveAll(r => r.id == room.id);
        archive.rooms.Insert(0, room);
        Save();
    }

    public static void Complete(int count)
    {
        if (Active == null || count <= Active.completed) return;
        Active.completed = count;
        Save();
    }

    private static void Save()
    {
        if (Read(Key) != null) PlayerPrefs.SetString(Key + ".backup", PlayerPrefs.GetString(Key));
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(archive));
        PlayerPrefs.Save();
    }
}
