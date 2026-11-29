using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// Editor-only tool: place Herb tiles on layers with the mouse and save them as
// Assets/Resources/Levels/level_XX.json in the same format the game already loads.
// Validation reuses GameplayPrototypeModel, so a level that passes here also loads in the game.
// Open it from the menu: Tools > Alchemy Tile Match > Level Editor.
public sealed class LevelEditorWindow : EditorWindow
{
    [Serializable]
    private sealed class EditorTile
    {
        public string herb;
        public int layer;
        public float x;
        public float y;
    }

    private const string LevelsFolder = "Assets/Resources/Levels";
    private const int MaxLevel = 10;
    private const int MaxLayer = 9;
    private const float BoardHalfWidth = 500f;   // 950 board width / 0.95 tile scale / 2
    private const float BoardHalfHeight = 473f;  // 900 board height / 0.95 tile scale / 2

    [SerializeField] private int levelId = 1;
    [SerializeField] private string levelName = "";
    [SerializeField] private List<EditorTile> tiles = new List<EditorTile>();
    [SerializeField] private int currentLayer;
    [SerializeField] private int brushHerb;
    [SerializeField] private bool eraseMode;
    [SerializeField] private float snapX = 75f;
    [SerializeField] private float snapY = 95f;
    [SerializeField] private int randomTypes = 3;
    [SerializeField] private int randomSeed = 1;
    [SerializeField] private int simulationRuns = 300;

    private Vector2 sidebarScroll;
    private Vector2 hoverWorld;
    private bool hasHover;
    private string simulationResult = "";
    private GUIStyle tileLabelStyle;

    [MenuItem("Tools/Alchemy Tile Match/Level Editor")]
    public static void Open()
    {
        LevelEditorWindow window = GetWindow<LevelEditorWindow>("Level Editor");
        window.minSize = new Vector2(900f, 640f);
        window.Show();
    }

    private void OnEnable()
    {
        wantsMouseMove = true;
    }

    // ---------------------------------------------------------------- GUI

    private void OnGUI()
    {
        if (tiles == null) tiles = new List<EditorTile>();
        if (tileLabelStyle == null)
        {
            tileLabelStyle = new GUIStyle(EditorStyles.boldLabel);
            tileLabelStyle.alignment = TextAnchor.MiddleCenter;
            tileLabelStyle.normal.textColor = Color.black;
        }

        List<string> errors = new List<string>();
        List<string> warnings = new List<string>();
        Validate(errors, warnings);

        using (new EditorGUILayout.HorizontalScope())
        {
            DrawSidebar(errors, warnings);
            DrawCanvas();
        }
    }

    private void DrawSidebar(List<string> errors, List<string> warnings)
    {
        using (new EditorGUILayout.VerticalScope(GUILayout.Width(330f)))
        {
            sidebarScroll = EditorGUILayout.BeginScrollView(sidebarScroll);

            EditorGUILayout.LabelField("Level", EditorStyles.boldLabel);
            string[] levelLabels = new string[MaxLevel];
            int[] levelValues = new int[MaxLevel];
            for (int i = 0; i < MaxLevel; i++)
            {
                levelLabels[i] = "Level " + (i + 1).ToString("00");
                levelValues[i] = i + 1;
            }
            levelId = EditorGUILayout.IntPopup("Level ID", levelId, levelLabels, levelValues);
            levelName = EditorGUILayout.TextField("Level Name", levelName);
            if (levelId == 1)
                EditorGUILayout.HelpBox(
                    "Level 1 can be loaded from the Level Json field of the scene instead of Resources/Levels. " +
                    "After saving, check the GameplayPrototype scene if Level 1 does not change.",
                    MessageType.Info);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Load from file")) LoadFromFile();
                if (GUILayout.Button("Clear")) ClearLevel();
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Layer", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("-", GUILayout.Width(28f))) currentLayer = Mathf.Max(0, currentLayer - 1);
                EditorGUILayout.LabelField("Current layer: " + currentLayer +
                    "  (" + CountOnLayer(currentLayer) + " tiles)");
                if (GUILayout.Button("+", GUILayout.Width(28f))) currentLayer = Mathf.Min(MaxLayer, currentLayer + 1);
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Brush", EditorStyles.boldLabel);
            eraseMode = GUILayout.Toolbar(eraseMode ? 1 : 0, new[] { "Place", "Erase" }) == 1;
            string[] herbs = GameplayPrototypeModel.HerbIds;
            brushHerb = Mathf.Clamp(brushHerb, 0, herbs.Length - 1);
            brushHerb = GUILayout.SelectionGrid(brushHerb, herbs, 2);
            snapX = Mathf.Max(5f, EditorGUILayout.FloatField("Snap X", snapX));
            snapY = Mathf.Max(5f, EditorGUILayout.FloatField("Snap Y", snapY));
            EditorGUILayout.HelpBox(
                "Left click or drag: place tile on the current layer. Right click: erase on the current layer. " +
                "Ctrl+Z undoes the last change.",
                MessageType.None);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Herb counts (each must be a multiple of 3)", EditorStyles.boldLabel);
            for (int i = 0; i < herbs.Length; i++)
            {
                int count = CountHerb(herbs[i]);
                string status = count % 3 == 0 ? "OK" : "needs " + (3 - count % 3) + " more or " + (count % 3) + " fewer";
                EditorGUILayout.LabelField(herbs[i], count + "  " + status);
            }
            EditorGUILayout.LabelField("Total tiles", tiles.Count.ToString());

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Assign herbs automatically", EditorStyles.boldLabel);
            randomTypes = EditorGUILayout.IntSlider("Herb types", randomTypes, 1, herbs.Length);
            randomSeed = EditorGUILayout.IntField("Seed", randomSeed);
            if (GUILayout.Button("Randomize herbs on all tiles")) RandomizeHerbs();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Difficulty check", EditorStyles.boldLabel);
            simulationRuns = Mathf.Clamp(EditorGUILayout.IntField("Simulated plays", simulationRuns), 10, 5000);
            using (new EditorGUI.DisabledScope(errors.Count > 0))
            {
                if (GUILayout.Button("Simulate with a simple bot")) simulationResult = Simulate(simulationRuns);
            }
            if (!string.IsNullOrEmpty(simulationResult))
                EditorGUILayout.HelpBox(simulationResult, MessageType.None);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Validation", EditorStyles.boldLabel);
            if (errors.Count == 0 && warnings.Count == 0)
                EditorGUILayout.HelpBox("No problems found.", MessageType.Info);
            foreach (string error in errors) EditorGUILayout.HelpBox(error, MessageType.Error);
            foreach (string warning in warnings) EditorGUILayout.HelpBox(warning, MessageType.Warning);

            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(errors.Count > 0))
            {
                if (GUILayout.Button("Save to level_" + levelId.ToString("00") + ".json", GUILayout.Height(30f)))
                    SaveToFile();
            }

            EditorGUILayout.EndScrollView();
        }
    }

    private void DrawCanvas()
    {
        Rect canvas = GUILayoutUtility.GetRect(100f, 100f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        float scale = Mathf.Min(canvas.width / (BoardHalfWidth * 2f), canvas.height / (BoardHalfHeight * 2f));
        Vector2 center = canvas.center;
        Event e = Event.current;

        HandleCanvasInput(canvas, scale, center, e);
        if (e.type != EventType.Repaint) return;

        EditorGUI.DrawRect(canvas, new Color(0.16f, 0.16f, 0.18f));
        Rect board = new Rect(center.x - BoardHalfWidth * scale, center.y - BoardHalfHeight * scale,
            BoardHalfWidth * 2f * scale, BoardHalfHeight * 2f * scale);
        EditorGUI.DrawRect(board, new Color(0.22f, 0.24f, 0.27f));
        DrawGrid(board, center, scale);

        List<EditorTile> ordered = new List<EditorTile>(tiles);
        ordered.Sort((a, b) => a.layer.CompareTo(b.layer));
        foreach (EditorTile tile in ordered)
        {
            Rect rect = TileRect(tile.x, tile.y, center, scale);
            bool onCurrent = tile.layer == currentLayer;
            Color color = HerbColor(tile.herb);
            color.a = onCurrent ? 1f : 0.6f;
            EditorGUI.DrawRect(rect, color);
            if (IsBlocked(tile)) EditorGUI.DrawRect(rect, new Color(0f, 0f, 0f, 0.45f));
            DrawBorder(rect, onCurrent ? Color.white : new Color(0f, 0f, 0f, 0.6f));
            tileLabelStyle.fontSize = Mathf.Max(8, Mathf.RoundToInt(30f * scale));
            GUI.Label(rect, ShortName(tile.herb) + "\nL" + tile.layer, tileLabelStyle);
        }

        if (hasHover && !eraseMode)
        {
            Vector2 snapped = Snap(hoverWorld);
            Rect ghost = TileRect(snapped.x, snapped.y, center, scale);
            bool valid = !OverlapsOnLayer(currentLayer, snapped.x, snapped.y);
            Color ghostColor = valid ? new Color(0.3f, 1f, 0.4f, 0.35f) : new Color(1f, 0.3f, 0.3f, 0.35f);
            EditorGUI.DrawRect(ghost, ghostColor);
            DrawBorder(ghost, valid ? Color.green : Color.red);
        }
    }

    private void DrawGrid(Rect board, Vector2 center, float scale)
    {
        Color line = new Color(1f, 1f, 1f, 0.06f);
        for (float x = 0f; x <= BoardHalfWidth; x += snapX)
        {
            EditorGUI.DrawRect(new Rect(center.x + x * scale, board.y, 1f, board.height), line);
            EditorGUI.DrawRect(new Rect(center.x - x * scale, board.y, 1f, board.height), line);
        }
        for (float y = 0f; y <= BoardHalfHeight; y += snapY)
        {
            EditorGUI.DrawRect(new Rect(board.x, center.y + y * scale, board.width, 1f), line);
            EditorGUI.DrawRect(new Rect(board.x, center.y - y * scale, board.width, 1f), line);
        }
        Color axis = new Color(1f, 1f, 1f, 0.18f);
        EditorGUI.DrawRect(new Rect(center.x, board.y, 1f, board.height), axis);
        EditorGUI.DrawRect(new Rect(board.x, center.y, board.width, 1f), axis);
    }

    private static void DrawBorder(Rect rect, Color color)
    {
        EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, 1f), color);
        EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), color);
        EditorGUI.DrawRect(new Rect(rect.x, rect.y, 1f, rect.height), color);
        EditorGUI.DrawRect(new Rect(rect.xMax - 1f, rect.y, 1f, rect.height), color);
    }

    private void HandleCanvasInput(Rect canvas, float scale, Vector2 center, Event e)
    {
        if (e.type == EventType.Repaint || e.type == EventType.Layout) return;

        bool inside = canvas.Contains(e.mousePosition);
        if (e.type == EventType.MouseMove || e.type == EventType.MouseDrag || e.type == EventType.MouseDown)
        {
            hasHover = inside;
            if (inside) hoverWorld = ScreenToWorld(e.mousePosition, center, scale);
            Repaint();
        }

        if (!inside) return;
        if (e.type != EventType.MouseDown && e.type != EventType.MouseDrag) return;
        if (e.button != 0 && e.button != 1) return;

        Vector2 world = ScreenToWorld(e.mousePosition, center, scale);
        if (eraseMode || e.button == 1) EraseAt(world);
        else PlaceAt(Snap(world));
        e.Use();
    }

    // ---------------------------------------------------------------- Editing

    private void PlaceAt(Vector2 position)
    {
        if (OverlapsOnLayer(currentLayer, position.x, position.y)) return;
        string[] herbs = GameplayPrototypeModel.HerbIds;
        if (brushHerb < 0 || brushHerb >= herbs.Length) return;

        Undo.RecordObject(this, "Place Tile");
        tiles.Add(new EditorTile
        {
            herb = herbs[brushHerb],
            layer = currentLayer,
            x = position.x,
            y = position.y
        });
        Repaint();
    }

    private void EraseAt(Vector2 world)
    {
        EditorTile best = null;
        float bestDistance = float.MaxValue;
        foreach (EditorTile tile in tiles)
        {
            if (tile.layer != currentLayer) continue;
            float dx = Mathf.Abs(world.x - tile.x);
            float dy = Mathf.Abs(world.y - tile.y);
            if (dx > GameplayPrototypeModel.TileWidth * 0.5f || dy > GameplayPrototypeModel.TileHeight * 0.5f)
                continue;
            float distance = dx * dx + dy * dy;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = tile;
            }
        }
        if (best == null) return;

        Undo.RecordObject(this, "Erase Tile");
        tiles.Remove(best);
        Repaint();
    }

    private void ClearLevel()
    {
        if (tiles.Count > 0 &&
            !EditorUtility.DisplayDialog("Clear level", "Remove all tiles from the editor?", "Clear", "Cancel"))
            return;
        Undo.RecordObject(this, "Clear Level");
        tiles.Clear();
        levelName = "";
        currentLayer = 0;
        simulationResult = "";
        Repaint();
    }

    private void RandomizeHerbs()
    {
        if (tiles.Count == 0 || tiles.Count % 3 != 0)
        {
            EditorUtility.DisplayDialog("Randomize herbs",
                "The tile count must be greater than 0 and divisible by 3. Current count: " + tiles.Count + ".", "OK");
            return;
        }

        string[] herbs = GameplayPrototypeModel.HerbIds;
        int types = Mathf.Clamp(randomTypes, 1, herbs.Length);
        System.Random random = new System.Random(randomSeed);
        List<string> pool = new List<string>();
        for (int group = 0; group < tiles.Count / 3; group++)
        {
            string herb = herbs[group % types];
            pool.Add(herb);
            pool.Add(herb);
            pool.Add(herb);
        }
        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            string swap = pool[i];
            pool[i] = pool[j];
            pool[j] = swap;
        }

        Undo.RecordObject(this, "Randomize Herbs");
        for (int i = 0; i < tiles.Count; i++) tiles[i].herb = pool[i];
        simulationResult = "";
        Repaint();
    }

    // ---------------------------------------------------------------- Rules (same as GameplayPrototypeModel)

    private bool OverlapsOnLayer(int layer, float x, float y)
    {
        foreach (EditorTile tile in tiles)
        {
            if (tile.layer == layer &&
                Mathf.Abs(tile.x - x) < GameplayPrototypeModel.TileWidth &&
                Mathf.Abs(tile.y - y) < GameplayPrototypeModel.TileHeight)
                return true;
        }
        return false;
    }

    private bool IsBlocked(EditorTile tile)
    {
        foreach (EditorTile other in tiles)
        {
            if (other.layer <= tile.layer) continue;
            if (Mathf.Abs(other.x - tile.x) < GameplayPrototypeModel.TileWidth &&
                Mathf.Abs(other.y - tile.y) < GameplayPrototypeModel.TileHeight)
                return true;
        }
        return false;
    }

    private void Validate(List<string> errors, List<string> warnings)
    {
        if (string.IsNullOrWhiteSpace(levelName)) errors.Add("Level name is empty.");
        if (tiles.Count == 0) errors.Add("The level has no tiles.");
        else if (tiles.Count % 3 != 0)
            errors.Add("Tile count is " + tiles.Count + ", which is not divisible by 3.");

        foreach (string herb in GameplayPrototypeModel.HerbIds)
        {
            int count = CountHerb(herb);
            if (count % 3 != 0) errors.Add(herb + " has " + count + " tiles (must be a multiple of 3).");
        }

        HashSet<int> layers = new HashSet<int>();
        int maxLayer = 0;
        foreach (EditorTile tile in tiles)
        {
            layers.Add(tile.layer);
            maxLayer = Mathf.Max(maxLayer, tile.layer);
        }
        if (tiles.Count > 0 && layers.Count < 2) errors.Add("The level needs at least two layers.");
        for (int layer = 0; layer <= maxLayer && tiles.Count > 0; layer++)
            if (!layers.Contains(layer)) warnings.Add("Layer " + layer + " is empty but higher layers are used.");

        int outside = 0;
        foreach (EditorTile tile in tiles)
        {
            if (Mathf.Abs(tile.x) + GameplayPrototypeModel.TileWidth * 0.5f > BoardHalfWidth ||
                Mathf.Abs(tile.y) + GameplayPrototypeModel.TileHeight * 0.5f > BoardHalfHeight)
                outside++;
        }
        if (outside > 0) warnings.Add(outside + " tile(s) extend outside the visible board area.");

        // Final authority: the game's own model. If this throws, the game would refuse the level.
        if (errors.Count == 0)
        {
            try { new GameplayPrototypeModel(BuildData()); }
            catch (Exception error) { errors.Add("Game model rejected the level: " + error.Message); }
        }
    }

    // ---------------------------------------------------------------- Save / load / simulate

    private GameplayPrototypeLevelData BuildData()
    {
        List<EditorTile> ordered = new List<EditorTile>(tiles);
        ordered.Sort((a, b) =>
        {
            int byLayer = b.layer.CompareTo(a.layer);
            if (byLayer != 0) return byLayer;
            int byY = b.y.CompareTo(a.y);
            return byY != 0 ? byY : a.x.CompareTo(b.x);
        });

        GameplayPrototypeTileData[] data = new GameplayPrototypeTileData[ordered.Count];
        Dictionary<int, int> indexPerLayer = new Dictionary<int, int>();
        for (int i = 0; i < ordered.Count; i++)
        {
            EditorTile source = ordered[i];
            int index;
            indexPerLayer.TryGetValue(source.layer, out index);
            index++;
            indexPerLayer[source.layer] = index;
            data[i] = new GameplayPrototypeTileData
            {
                id = "L" + levelId.ToString("00") + "_" + source.layer + "_" + index.ToString("00"),
                herb = source.herb,
                layer = source.layer,
                x = source.x,
                y = source.y
            };
        }

        return new GameplayPrototypeLevelData
        {
            levelId = levelId,
            levelName = (levelName ?? "").Trim(),
            tiles = data
        };
    }

    private string LevelFilePath(int id)
    {
        return Path.Combine(Application.dataPath, "Resources", "Levels", "level_" + id.ToString("00") + ".json");
    }

    private void SaveToFile()
    {
        string path = LevelFilePath(levelId);
        bool exists = File.Exists(path);
        if (exists && !EditorUtility.DisplayDialog("Overwrite level",
            "level_" + levelId.ToString("00") + ".json already exists. The old file will be copied to Tools/LevelBackups first. Continue?",
            "Save", "Cancel"))
            return;

        try
        {
            if (exists)
            {
                string backupFolder = Path.Combine(Application.dataPath, "..", "Tools", "LevelBackups");
                Directory.CreateDirectory(backupFolder);
                string backupName = "level_" + levelId.ToString("00") + "_" +
                    DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".json";
                File.Copy(path, Path.Combine(backupFolder, backupName), false);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, JsonUtility.ToJson(BuildData(), true), new UTF8Encoding(false));
            AssetDatabase.Refresh();
            Debug.Log("LevelEditor: saved " + LevelsFolder + "/level_" + levelId.ToString("00") + ".json (" +
                tiles.Count + " tiles).");
        }
        catch (Exception error)
        {
            Debug.LogError("LevelEditor: could not save level: " + error.Message);
            EditorUtility.DisplayDialog("Save failed", error.Message, "OK");
        }
    }

    private void LoadFromFile()
    {
        string path = LevelFilePath(levelId);
        if (!File.Exists(path))
        {
            EditorUtility.DisplayDialog("Load level", "level_" + levelId.ToString("00") + ".json does not exist.", "OK");
            return;
        }

        GameplayPrototypeLevelData data;
        try { data = JsonUtility.FromJson<GameplayPrototypeLevelData>(File.ReadAllText(path)); }
        catch (Exception error)
        {
            Debug.LogError("LevelEditor: could not read level: " + error.Message);
            return;
        }
        if (data == null || data.tiles == null)
        {
            EditorUtility.DisplayDialog("Load level", "The file has no tile data.", "OK");
            return;
        }

        Undo.RecordObject(this, "Load Level");
        tiles.Clear();
        int skipped = 0;
        foreach (GameplayPrototypeTileData source in data.tiles)
        {
            if (source == null || Array.IndexOf(GameplayPrototypeModel.HerbIds, source.herb) < 0)
            {
                skipped++;
                continue;
            }
            tiles.Add(new EditorTile { herb = source.herb, layer = source.layer, x = source.x, y = source.y });
        }
        levelName = data.levelName ?? "";
        currentLayer = 0;
        simulationResult = "";
        if (skipped > 0)
            EditorUtility.DisplayDialog("Load level",
                skipped + " tile(s) were skipped because their herb is not in the current herb list.", "OK");
        Repaint();
    }

    // A rough difficulty signal, not a proof of solvability. The bot prefers tiles that complete or extend a Tray match.
    private string Simulate(int runs)
    {
        GameplayPrototypeLevelData data = BuildData();
        System.Random random = new System.Random(12345);
        int wins = 0;
        int losses = 0;
        int stuck = 0;

        for (int run = 0; run < runs; run++)
        {
            GameplayPrototypeModel model;
            try { model = new GameplayPrototypeModel(data); }
            catch (Exception error) { return "Simulation failed: " + error.Message; }

            GameStateManager state = new GameStateManager(model, null);
            int guard = 0;
            while (state.State == PrototypeGameState.Playing && guard++ < 2000)
            {
                GameplayPrototypeModel.Tile pick = PickTile(model, random);
                if (pick == null || !state.TrySelect(pick)) break;
            }

            if (state.State == PrototypeGameState.Complete) wins++;
            else if (state.State == PrototypeGameState.Failed) losses++;
            else stuck++;
        }

        return "Simple bot, " + runs + " plays: " + wins + " won (" + (100f * wins / runs).ToString("0.0") +
            "%), " + losses + " lost, " + stuck + " stuck. Use it only to compare levels; a low rate may still be solvable by a human.";
    }

    private static GameplayPrototypeModel.Tile PickTile(GameplayPrototypeModel model, System.Random random)
    {
        List<GameplayPrototypeModel.Tile> available = new List<GameplayPrototypeModel.Tile>();
        foreach (GameplayPrototypeModel.Tile tile in model.Tiles)
            if (!tile.Taken && !model.IsBlocked(tile)) available.Add(tile);
        if (available.Count == 0) return null;

        for (int wanted = 2; wanted >= 1; wanted--)
        {
            List<GameplayPrototypeModel.Tile> preferred = new List<GameplayPrototypeModel.Tile>();
            foreach (GameplayPrototypeModel.Tile tile in available)
            {
                int inTray = 0;
                foreach (int herb in model.Tray) if (herb == tile.Herb) inTray++;
                if (inTray == wanted) preferred.Add(tile);
            }
            if (preferred.Count > 0) return preferred[random.Next(preferred.Count)];
        }
        return available[random.Next(available.Count)];
    }

    // ---------------------------------------------------------------- Helpers

    private int CountHerb(string herb)
    {
        int count = 0;
        foreach (EditorTile tile in tiles) if (tile.herb == herb) count++;
        return count;
    }

    private int CountOnLayer(int layer)
    {
        int count = 0;
        foreach (EditorTile tile in tiles) if (tile.layer == layer) count++;
        return count;
    }

    private Vector2 Snap(Vector2 world)
    {
        return new Vector2(Mathf.Round(world.x / snapX) * snapX, Mathf.Round(world.y / snapY) * snapY);
    }

    private static Vector2 ScreenToWorld(Vector2 screen, Vector2 center, float scale)
    {
        return new Vector2((screen.x - center.x) / scale, (center.y - screen.y) / scale);
    }

    private static Rect TileRect(float x, float y, Vector2 center, float scale)
    {
        float width = GameplayPrototypeModel.TileWidth * scale;
        float height = GameplayPrototypeModel.TileHeight * scale;
        return new Rect(center.x + x * scale - width * 0.5f, center.y - y * scale - height * 0.5f, width, height);
    }

    private static Color HerbColor(string herb)
    {
        int index = Array.IndexOf(GameplayPrototypeModel.HerbIds, herb);
        if (index < 0) return Color.gray;
        return Color.HSVToRGB(index / (float)Mathf.Max(1, GameplayPrototypeModel.HerbIds.Length), 0.45f, 0.95f);
    }

    private static string ShortName(string herb)
    {
        if (string.IsNullOrEmpty(herb)) return "?";
        string[] words = herb.Split(' ');
        StringBuilder result = new StringBuilder();
        foreach (string word in words) if (word.Length > 0) result.Append(char.ToUpperInvariant(word[0]));
        return result.ToString();
    }
}
