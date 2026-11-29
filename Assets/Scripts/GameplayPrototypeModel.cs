using System;
using System.Collections.Generic;

// Board coordinates are reference-canvas units. No Unity objects live in game state.
public sealed class GameplayPrototypeModel
{
    public const int TrayCapacity = 7;
    public const float TileWidth = 145f;
    public const float TileHeight = 165f;

    public static readonly string[] HerbIds =
    {
        "Moon Mint", "Dawn Flower", "Crystal Dew", "Vital Root", "Ember Mushroom", "Night Berry",
        "Chamomile", "Turmeric", "Ginger", "Rose"
    };

    public sealed class Tile
    {
        public readonly string Id;
        public int Herb;
        public readonly int InitialHerb;
        public readonly int Layer;
        public readonly float X;
        public readonly float Y;
        public bool Taken;

        public Tile(string id, int herb, int layer, float x, float y)
        {
            Id = id;
            Herb = herb;
            InitialHerb = herb;
            Layer = layer;
            X = x;
            Y = y;
        }
    }

    public readonly List<Tile> Tiles = new List<Tile>();
    public readonly List<int> Tray = new List<int>();
    public readonly List<Tile> ReservedTiles = new List<Tile>();
    private readonly List<Tile> trayTiles = new List<Tile>();
    private readonly List<Tile> selectionHistory = new List<Tile>();
    public readonly int[] Collected = new int[HerbIds.Length];
    public readonly int LevelId;
    public readonly string LevelName;

    public GameplayPrototypeModel(GameplayPrototypeLevelData data)
    {
        if (data == null || data.levelId <= 0 || string.IsNullOrWhiteSpace(data.levelName) ||
            data.tiles == null || data.tiles.Length == 0 || data.tiles.Length % 3 != 0)
            throw new ArgumentException("Level needs a positive ID, a name, and a tile count divisible by 3.");

        LevelId = data.levelId;
        LevelName = data.levelName;
        var ids = new HashSet<string>();
        var counts = new int[HerbIds.Length];
        var layers = new HashSet<int>();

        foreach (GameplayPrototypeTileData source in data.tiles)
        {
            if (source == null || string.IsNullOrEmpty(source.id) || !ids.Add(source.id))
                throw new ArgumentException("Tile IDs must be present and unique.");
            int herb = Array.IndexOf(HerbIds, source.herb);
            if (herb < 0 || source.layer < 0 || float.IsNaN(source.x) ||
                float.IsInfinity(source.x) || float.IsNaN(source.y) || float.IsInfinity(source.y))
                throw new ArgumentException("Invalid tile herb, layer or position: " + source.id);
            counts[herb]++;
            layers.Add(source.layer);
            Tiles.Add(new Tile(source.id, herb, source.layer, source.x, source.y));
        }

        for (int i = 0; i < Tiles.Count; i++)
        {
            for (int j = i + 1; j < Tiles.Count; j++)
            {
                Tile a = Tiles[i];
                Tile b = Tiles[j];
                if (a.Layer == b.Layer && Math.Abs(a.X - b.X) < TileWidth &&
                    Math.Abs(a.Y - b.Y) < TileHeight)
                    throw new ArgumentException("Tiles on the same layer overlap: " + a.Id + ", " + b.Id);
            }
        }

        if (layers.Count < 2)
            throw new ArgumentException("Level requires at least two layers.");
        foreach (int count in counts)
            if (count % 3 != 0)
                throw new ArgumentException("Each herb count must be divisible by 3.");

        Tiles.Sort((a, b) => a.Layer.CompareTo(b.Layer));
    }

    public bool IsBlocked(Tile tile)
    {
        foreach (Tile other in Tiles)
        {
            if (other.Taken || other.Layer <= tile.Layer)
                continue;
            if (Math.Abs(other.X - tile.X) < TileWidth &&
                Math.Abs(other.Y - tile.Y) < TileHeight)
                return true;
        }
        return false;
    }

    public bool TrySelect(Tile tile)
    {
        if (tile == null || !Tiles.Contains(tile) || tile.Taken || IsBlocked(tile) || Tray.Count >= TrayCapacity)
            return false;

        tile.Taken = true;
        int insertAt = Tray.LastIndexOf(tile.Herb);
        insertAt = insertAt < 0 ? Tray.Count : insertAt + 1;
        Tray.Insert(insertAt, tile.Herb);
        trayTiles.Insert(insertAt, tile);
        selectionHistory.Add(tile);

        ResolveMatch(tile.Herb);
        return true;
    }

    private void ResolveMatch(int herb)
    {
        int count = 0;
        foreach (int value in Tray)
            if (value == herb) count++;
        if (count < 3) return;

        for (int i = Tray.Count - 1; i >= 0 && count > 0; i--)
        {
            if (Tray[i] != herb) continue;
            selectionHistory.Remove(trayTiles[i]);
            trayTiles.RemoveAt(i);
            Tray.RemoveAt(i);
            count--;
        }
        Collected[herb]++;
    }

    public bool CanUndo => selectionHistory.Count > 0;

    public bool TryUndo()
    {
        if (!CanUndo) return false;
        int last = selectionHistory.Count - 1;
        Tile tile = selectionHistory[last];
        int trayIndex = trayTiles.IndexOf(tile);
        if (trayIndex < 0) return false;
        selectionHistory.RemoveAt(last);
        trayTiles.RemoveAt(trayIndex);
        Tray.RemoveAt(trayIndex);
        tile.Taken = false;
        return true;
    }

    public bool CanShuffle
    {
        get
        {
            int firstHerb = -1;
            foreach (Tile tile in Tiles)
            {
                if (tile.Taken || IsBlocked(tile)) continue;
                if (firstHerb < 0) firstHerb = tile.Herb;
                else if (tile.Herb != firstHerb) return true;
            }
            return false;
        }
    }

    public bool TryShuffle(Random random)
    {
        if (random == null || !CanShuffle) return false;
        var selectable = new List<Tile>();
        foreach (Tile tile in Tiles)
            if (!tile.Taken && !IsBlocked(tile)) selectable.Add(tile);
        var herbs = new int[selectable.Count];
        for (int i = 0; i < herbs.Length; i++) herbs[i] = selectable[i].Herb;
        for (int i = herbs.Length - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            int value = herbs[i];
            herbs[i] = herbs[j];
            herbs[j] = value;
        }
        bool changed = false;
        for (int i = 0; i < herbs.Length; i++)
            if (herbs[i] != selectable[i].Herb) changed = true;
        if (!changed)
        {
            int other = 1;
            while (herbs[other] == herbs[0]) other++;
            int value = herbs[0];
            herbs[0] = herbs[other];
            herbs[other] = value;
        }
        for (int i = 0; i < herbs.Length; i++) selectable[i].Herb = herbs[i];
        return true;
    }

    public bool CanReserve => ReservedTiles.Count == 0 && Tray.Count > 0;

    public bool TryReserve()
    {
        if (!CanReserve) return false;
        int first = Math.Max(0, Tray.Count - 3);
        for (int i = first; i < trayTiles.Count; i++)
        {
            Tile tile = trayTiles[i];
            ReservedTiles.Add(tile);
            selectionHistory.Remove(tile);
        }
        trayTiles.RemoveRange(first, trayTiles.Count - first);
        Tray.RemoveRange(first, Tray.Count - first);
        return true;
    }

    public bool TryReturnReserved(int index)
    {
        if (index < 0 || index >= ReservedTiles.Count || Tray.Count >= TrayCapacity)
            return false;
        Tile tile = ReservedTiles[index];
        ReservedTiles.RemoveAt(index);
        int insertAt = Tray.LastIndexOf(tile.Herb);
        insertAt = insertAt < 0 ? Tray.Count : insertAt + 1;
        Tray.Insert(insertAt, tile.Herb);
        trayTiles.Insert(insertAt, tile);
        selectionHistory.Add(tile);
        ResolveMatch(tile.Herb);
        return true;
    }

    public void Reset()
    {
        foreach (Tile tile in Tiles)
        {
            tile.Taken = false;
            tile.Herb = tile.InitialHerb;
        }
        Tray.Clear();
        trayTiles.Clear();
        selectionHistory.Clear();
        ReservedTiles.Clear();
        Array.Clear(Collected, 0, Collected.Length);
    }

    public int RemainingTileCount
    {
        get
        {
            int count = 0;
            foreach (Tile tile in Tiles)
                if (!tile.Taken) count++;
            return count;
        }
    }
}
