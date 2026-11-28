using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// The visual and navigation source is the connected "Prototype Flow" page in Figma.
// Gameplay tiles and inventory are still driven by the Unity model.
public sealed class FigmaFlowPlayer : MonoBehaviour
{
    [Serializable] private sealed class FlowData
    {
        public Screen[] screens;
        public Link[] links;
    }

    [Serializable] private sealed class Screen
    {
        public string id;
        public string name;
        public string image;
    }

    [Serializable] private sealed class Link
    {
        public string screen;
        public string name;
        public int x, y, w, h;
        public string to;
    }

    private const string Home = "284:5260";
    private const string Gameplay = "284:5300";
    private const string Loading = "284:5457";
    private const string Win = "284:8039";
    private const string TrayFull = "284:8235";
    private const string Shop = "284:5483";
    private const string Workshop = "284:6944";
    private const string CoolingPotion = "284:7019";
    private const string MissingHerbs = "284:8762";
    private const string MissingCoins = "284:8856";
    private const string Settings = "284:8604";

    private GameplayPrototypeController game;
    private PrototypeProgress progress;
    private FlowData flow;
    private Canvas canvas;
    private RectTransform stage;
    private readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
    private readonly RectTransform[] traySlots = new RectTransform[7];
    private readonly Image[] trayFaces = new Image[7];
    private readonly Image[] trayHerbs = new Image[7];
    private string current;
    private string settingsReturn = Home;
    private Coroutine loading;

    public void Initialize(GameplayPrototypeController controller, PrototypeProgress save)
    {
        game = controller;
        progress = save;
        TextAsset asset = Resources.Load<TextAsset>("FigmaFlow");
        if (asset == null || (flow = JsonUtility.FromJson<FlowData>(asset.text)) == null ||
            flow.screens == null || flow.links == null)
        {
            Debug.LogError("FigmaFlowPlayer: FigmaFlow.json is missing or invalid.");
            enabled = false;
            return;
        }

        var root = new GameObject("Figma Prototype Flow", typeof(RectTransform),
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(941, 1672);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = .5f;
        stage = root.GetComponent<RectTransform>();
        stage.anchorMin = Vector2.zero;
        stage.anchorMax = Vector2.one;
        stage.offsetMin = stage.offsetMax = Vector2.zero;
        ShowHome();
    }

    public void ShowHome() => ShowScreen(Home);

    public void ShowGameplaySettings()
    {
        settingsReturn = Gameplay;
        ShowScreen(Settings);
    }

    public void ShowResult(bool complete)
    {
        if (current != Gameplay) return;
        ShowScreen(complete ? Win : TrayFull);
    }

    public void ShowScreen(string id)
    {
        if (canvas == null) return;
        Screen screen = Array.Find(flow.screens, s => s.id == id);
        if (screen == null)
        {
            Debug.LogWarning("FigmaFlowPlayer: unknown screen " + id);
            return;
        }
        if (loading != null)
        {
            StopCoroutine(loading);
            loading = null;
        }

        current = id;
        game.SetGameplayVisible(id == Gameplay);
        for (int i = 0; i < traySlots.Length; i++)
        {
            traySlots[i] = null;
            trayFaces[i] = null;
            trayHerbs[i] = null;
        }
        for (int i = stage.childCount - 1; i >= 0; --i)
        {
            Transform child = stage.GetChild(i);
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
        if (id == Gameplay)
            BuildGameplay();
        else
            AddImage(screen.image, 0, 0, 941, 1672);

        foreach (Link link in flow.links)
        {
            if (link.screen != id || link.w <= 0 || link.h <= 0) continue;
            Link captured = link;
            var hit = new GameObject("Hit / " + link.name, typeof(RectTransform),
                typeof(Image), typeof(Button));
            hit.transform.SetParent(stage, false);
            Place(hit.GetComponent<RectTransform>(), link.x, link.y, link.w, link.h);
            Image image = hit.GetComponent<Image>();
            image.color = new Color(1, 1, 1, .001f);
            Button button = hit.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => Follow(captured));
        }
        if (id == Loading)
            loading = StartCoroutine(FinishLoading());
    }

    private IEnumerator FinishLoading()
    {
        yield return new WaitForSeconds(.55f);
        loading = null;
        ShowScreen(Gameplay);
    }

    private void BuildGameplay()
    {
        AddImage("FigmaScreens/proto_part_284_5301", 0, 0, 941, 1672);
        AddImage("FigmaScreens/proto_part_284_5302", 0, 0, 941, 1672);
        AddImage("FigmaScreens/proto_part_284_5303", 0, 40, 941, 160);
        AddImage("FigmaScreens/proto_part_284_5447", 20, 1110, 900, 214);
        AddImage("FigmaScreens/proto_part_284_5307", 45, 1370, 850, 186);
        BuildTrayTiles();
        RefreshTray(game.GetTrayHerbs());

        // Figma leaves the booster effects to Unity. Hit areas follow its five icon positions.
        for (int i = 0; i < 5; i++)
        {
            int booster = i;
            var hit = new GameObject("Booster / " + i, typeof(RectTransform),
                typeof(Image), typeof(Button));
            hit.transform.SetParent(stage, false);
            Place(hit.GetComponent<RectTransform>(), 45 + i * 173, 1389, 153, 166);
            Image image = hit.GetComponent<Image>();
            image.color = new Color(1, 1, 1, .001f);
            hit.GetComponent<Button>().onClick.AddListener(() => game.UseFigmaBooster(booster));
        }
    }

    private void BuildTrayTiles()
    {
        // The empty wells in the Figma tray image are at x=63+114*i,
        // y=47 relative to the 900x214 tray artwork. The live tile is
        // inset from that well and uses the same Canvas as the artwork.
        for (int i = 0; i < traySlots.Length; i++)
        {
            var slot = new GameObject("Live tray tile " + (i + 1), typeof(RectTransform));
            slot.transform.SetParent(stage, false);
            RectTransform rect = slot.GetComponent<RectTransform>();
            Place(rect, 85 + i * 114, 1159, 100, 112);
            traySlots[i] = rect;

            var face = new GameObject("Cream tile", typeof(RectTransform), typeof(Image));
            face.transform.SetParent(rect, false);
            RectTransform faceRect = face.GetComponent<RectTransform>();
            faceRect.anchorMin = Vector2.zero;
            faceRect.anchorMax = Vector2.one;
            faceRect.offsetMin = faceRect.offsetMax = Vector2.zero;
            Image faceImage = face.GetComponent<Image>();
            faceImage.sprite = game.GetTrayTileSprite();
            faceImage.type = Image.Type.Sliced;
            faceImage.color = new Color(1f, .94f, .78f);
            faceImage.raycastTarget = false;
            trayFaces[i] = faceImage;

            var icon = new GameObject("Herb centered", typeof(RectTransform), typeof(Image));
            icon.transform.SetParent(rect, false);
            RectTransform iconRect = icon.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(.10f, .10f);
            iconRect.anchorMax = new Vector2(.90f, .90f);
            iconRect.offsetMin = iconRect.offsetMax = Vector2.zero;
            Image herbImage = icon.GetComponent<Image>();
            herbImage.preserveAspect = true;
            herbImage.raycastTarget = false;
            trayHerbs[i] = herbImage;
        }
    }

    public Vector3 GetTraySlotWorldCenter(int index)
    {
        if (index < 0 || index >= traySlots.Length || traySlots[index] == null)
            return stage.TransformPoint(Vector3.zero);
        RectTransform slot = traySlots[index];
        return slot.TransformPoint(slot.rect.center);
    }

    public void RefreshTray(IReadOnlyList<int> herbs)
    {
        if (current != Gameplay || herbs == null) return;
        for (int i = 0; i < traySlots.Length; i++)
        {
            if (trayFaces[i] == null) continue;
            bool filled = i < herbs.Count;
            trayFaces[i].gameObject.SetActive(filled);
            Sprite sprite = filled ? game.GetHerbSprite(herbs[i]) : null;
            trayHerbs[i].sprite = sprite;
            trayHerbs[i].gameObject.SetActive(sprite != null);
        }
    }

    private void Follow(Link link)
    {
        if (current == Loading) return;
        if (current == Gameplay && link.to == Settings) settingsReturn = Gameplay;
        else if (current != Settings && link.to == Settings) settingsReturn = current;

        if (current == Settings && link.name == "Button / Close")
        {
            ShowScreen(settingsReturn);
            return;
        }
        if (current == Win && link.name == "Button / Continue")
            game.ContinueFromFlow();
        if (current == TrayFull && link.name == "Button / Play On")
            game.ResumeFromTrayFull();
        if (current == "284:8429" && link.name == "Button / Leave")
            game.RetryFromFlow();
        if (current == "284:6599" && link.name == "Button / Leave")
            game.RetryFromFlow();

        if (current == Shop && link.name == "BTN_Shop_Purchase_Backplate")
        {
            if (link.to == "292:10858")
            {
                if (!progress.TrySpendGold(250)) { ShowScreen(MissingCoins); return; }
            }
            else
            {
                int booster = link.to == "284:8928" ? 0 :
                    link.to == "292:11021" ? 1 : 2;
                if (!progress.BuyBooster(booster)) { ShowScreen(MissingCoins); return; }
            }
            PrototypeProgressStore.Save(progress);
        }

        if (current == "292:11665" && link.name == "Button / Brew")
        {
            if (!progress.Brew(1)) { ShowScreen(MissingHerbs); return; }
            PrototypeProgressStore.Save(progress);
        }
        ShowScreen(link.to);
    }

    private void AddImage(string resource, int x, int y, int w, int h)
    {
        if (!sprites.TryGetValue(resource, out Sprite sprite))
        {
            Texture2D texture = Resources.Load<Texture2D>(resource);
            if (texture == null)
            {
                Debug.LogError("FigmaFlowPlayer: missing screen image " + resource);
                return;
            }
            sprite = Sprite.Create(texture,
                new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f));
            sprites.Add(resource, sprite);
        }
        var go = new GameObject(resource, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(stage, false);
        Place(go.GetComponent<RectTransform>(), x, y, w, h);
        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
    }

    private static void Place(RectTransform rect, int x, int y, int w, int h)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(w, h);
    }

    private void OnDestroy()
    {
        foreach (Sprite sprite in sprites.Values)
            if (sprite != null) Destroy(sprite);
    }
}
