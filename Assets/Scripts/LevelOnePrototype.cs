using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

public class LevelOnePrototype : MonoBehaviour
{
    // 0 = Mint, 1 = Flower, 2 = Dew, 3 = Root.
    readonly string[] herbNames = { "Mint", "Flower", "Dew", "Root" };

    readonly Color[] herbColors =
    {
        new Color(0.45f, 0.85f, 0.58f),
        new Color(0.98f, 0.62f, 0.76f),
        new Color(0.48f, 0.77f, 0.98f),
        new Color(0.90f, 0.72f, 0.42f)
    };

    class Tile
    {
        public int herb;
        public int layer;
        public Vector2 position;
        public bool taken;
        public Button button;
    }

    readonly List<Tile> tiles = new List<Tile>();
    readonly List<int> tray = new List<int>();
    readonly List<Text> slots = new List<Text>();

    readonly int[] collected = new int[4];

    [Header("Level Data")]
    [SerializeField] TextAsset levelJson;

    [Header("Board")]
    [SerializeField] RectTransform board;
    [SerializeField] Button tilePrefab;

    [Header("Interface")]
    [SerializeField] Text statusText;
    [SerializeField] Text rewardText;
    [SerializeField] Text[] trayLabels = new Text[7];
    [SerializeField] Button retryButton;
    [SerializeField] Button testFailButton;

    LevelLayoutData loadedLevel;

    bool ended;
    bool failTest;
    const int Capacity = 7;

    void Start()
    {
        Screen.orientation = ScreenOrientation.LandscapeLeft;

        if (levelJson == null || board == null || tilePrefab == null ||
            statusText == null || rewardText == null ||
            retryButton == null || testFailButton == null ||
            trayLabels == null || trayLabels.Length != Capacity)
        {
            Debug.LogError("GameManager: chua gan du tham chieu Inspector.");
            enabled = false;
            return;
        }

        foreach (Text label in trayLabels)
        {
            if (label == null)
            {
                Debug.LogError("GameManager: Tray Labels dang co o trong.");
                enabled = false;
                return;
            }
        }

        try
        {
            loadedLevel = JsonUtility.FromJson<LevelLayoutData>(levelJson.text);
        }
        catch (System.Exception error)
        {
            Debug.LogError("JSON khong hop le: " + error.Message);
            enabled = false;
            return;
        }

        if (loadedLevel == null ||
            loadedLevel.tiles == null ||
            loadedLevel.tiles.Length == 0)
        {
            Debug.LogError("JSON khong co danh sach tiles.");
            enabled = false;
            return;
        }

        int[] counts = new int[herbNames.Length];

        foreach (TileLayoutData tile in loadedLevel.tiles)
        {
            if (tile == null ||
                tile.herb < 0 || tile.herb >= herbNames.Length ||
                tile.layer < 0 ||
                float.IsNaN(tile.x) || float.IsInfinity(tile.x) ||
                float.IsNaN(tile.y) || float.IsInfinity(tile.y))
            {
                Debug.LogError("JSON co tile sai Herb, Layer hoac toa do.");
                enabled = false;
                return;
            }

            counts[tile.herb]++;
        }

        foreach (int count in counts)
        {
            if (count % 3 != 0)
            {
                Debug.LogError("So tile cua tung Herb phai chia het cho 3.");
                enabled = false;
                return;
            }
        }

        CreateInterface();
        LoadLevel(false);
    }

    void CreateInterface()
    {
        slots.Clear();
        slots.AddRange(trayLabels);

        retryButton.onClick.RemoveAllListeners();
        retryButton.onClick.AddListener(() => LoadLevel(failTest));

        testFailButton.onClick.RemoveAllListeners();
        testFailButton.onClick.AddListener(() => LoadLevel(true));
    }

    void LoadLevel(bool testMode)
    {
        foreach (Tile tile in tiles)
        {
            if (tile.button != null)
            {
                // Ẩn ngay để không chồng hình trong lúc chờ Destroy.
                tile.button.gameObject.SetActive(false);
                Destroy(tile.button.gameObject);
            }
        }

        tiles.Clear();
        tray.Clear();
        System.Array.Clear(collected, 0, collected.Length);

        ended = false;
        failTest = testMode;

        if (testMode)
        {
            int[] herbs = { 0, 0, 1, 1, 2, 2, 3 };

            for (int i = 0; i < herbs.Length; i++)
            {
                AddTile(
                    herbs[i],
                    new Vector2((i - 3) * 95, 0),
                    0);
            }
        }
        else
        {
            // Tạo tầng thấp trước để tầng cao được vẽ lên trên.
            List<TileLayoutData> ordered =
                new List<TileLayoutData>(loadedLevel.tiles);

            ordered.Sort((a, b) => a.layer.CompareTo(b.layer));

            foreach (TileLayoutData tile in ordered)
            {
                AddTile(
                    tile.herb,
                    new Vector2(tile.x, tile.y),
                    tile.layer);
            }
        }

        Refresh();
    }

    void AddTile(int herb, Vector2 position, int layer)
    {
        Button button = Instantiate(tilePrefab, board);

        button.gameObject.SetActive(true);
        button.name = herbNames[herb] + "_L" + layer;

        RectTransform rect = button.GetComponent<RectTransform>();

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        rect.anchoredPosition = position;

        Text label = button.GetComponentInChildren<Text>(true);

        if (label != null)
            label.text = herbNames[herb] + "\nL" + layer;

        Tile tile = new Tile
        {
            herb = herb,
            layer = layer,
            position = position,
            button = button
        };

        tiles.Add(tile);

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => SelectTile(tile));
    }

    bool IsBlocked(Tile tile)
    {
        RectTransform rect =
            tile.button.GetComponent<RectTransform>();

        foreach (Tile other in tiles)
        {
            if (other.taken || other.layer <= tile.layer)
                continue;

            RectTransform otherRect =
                other.button.GetComponent<RectTransform>();

            Vector2 distance = other.position - tile.position;

            float overlapX =
                (rect.rect.width + otherRect.rect.width) * 0.5f;

            float overlapY =
                (rect.rect.height + otherRect.rect.height) * 0.5f;

            if (Mathf.Abs(distance.x) < overlapX &&
                Mathf.Abs(distance.y) < overlapY)
            {
                return true;
            }
        }

        return false;
    }

    void SelectTile(Tile tile)
    {
        if (ended || tile.taken || IsBlocked(tile) ||
            tray.Count >= Capacity)
            return;

        tile.taken = true;
        tile.button.gameObject.SetActive(false);
        tray.Add(tile.herb);

        ResolveMatches();
        Refresh();
    }

    void ResolveMatches()
    {
        for (int herb = 0; herb < herbNames.Length; herb++)
        {
            int count = tray.FindAll(value => value == herb).Count;

            while (count >= 3)
            {
                for (int i = 0; i < 3; i++)
                    tray.Remove(herb);

                collected[herb]++;
                count -= 3;
            }
        }
    }

    void Refresh()
    {
        int remaining = 0;

        foreach (Tile tile in tiles)
        {
            if (tile.taken)
                continue;

            remaining++;
            bool blocked = IsBlocked(tile);

            tile.button.interactable = !ended && !blocked;
            tile.button.GetComponent<Image>().color =
                blocked ? Color.gray : herbColors[tile.herb];
        }

        for (int i = 0; i < Capacity; i++)
        {
            slots[i].text =
                i < tray.Count ? herbNames[tray[i]] : "-";

            slots[i].transform.parent.GetComponent<Image>().color =
                i < tray.Count ? herbColors[tray[i]] : Color.white;
        }

        rewardText.text =
            "Collected: Mint " + collected[0] +
            " | Flower " + collected[1] +
            " | Dew " + collected[2] +
            " | Root " + collected[3];

        if (remaining == 0 && tray.Count == 0)
        {
            ended = true;
            statusText.text = "LEVEL COMPLETE!";
        }
        else if (tray.Count >= Capacity)
        {
            ended = true;
            statusText.text = "TRAY FULL - RETRY";
        }
        else
        {
            statusText.text =
                (failTest
    ? "FAIL TEST"
    : "LEVEL " + loadedLevel.levelId + " - " + loadedLevel.levelName) +
                " | Board: " + remaining +
                " | Tray: " + tray.Count + "/7";
        }

        if (ended)
        {
            foreach (Tile tile in tiles)
                tile.button.interactable = false;
        }
    }
}
