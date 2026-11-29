using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

public sealed class GameplayPrototypeController : MonoBehaviour
{
    [SerializeField] private TextAsset levelJson;

    private readonly Dictionary<GameplayPrototypeModel.Tile, Button> tileButtons =
        new Dictionary<GameplayPrototypeModel.Tile, Button>();
    private readonly Dictionary<GameplayPrototypeModel.Tile, Image> tileArt =
        new Dictionary<GameplayPrototypeModel.Tile, Image>();
    private readonly Dictionary<GameplayPrototypeModel.Tile, Image> tileDepth =
        new Dictionary<GameplayPrototypeModel.Tile, Image>();
    private readonly Image[] slotImages = new Image[GameplayPrototypeModel.TrayCapacity];
    private readonly Image[] slotArt = new Image[GameplayPrototypeModel.TrayCapacity];
    private readonly Text[] slotLabels = new Text[GameplayPrototypeModel.TrayCapacity];
    private readonly System.Random shuffleRandom = new System.Random();
    private readonly Text[] collectedLabels = new Text[GameplayPrototypeModel.HerbIds.Length];
    private GameplayPrototypeModel model;
    private GameStateManager gameState;
    private PrototypeProgress progress;
    private PrototypeAudioManager audioManager;
    private PrototypeVisualEffects visualEffects;
    private PrototypeGameState lastAnnouncedState = PrototypeGameState.Playing;
    private GameObject uiRoot;
    private RectTransform board;
    private Text boardCount;
    private Text trayTitle;
    private GameObject endOverlay;
    private Text endTitle;
    private Text endDetails;
    private GameObject levelSelectOverlay;
    private Button levelSelectButton;
    private GameObject workshopOverlay;
    private Text workshopGold;
    private Text workshopFeedback;
    private readonly Text[] workshopHerbs = new Text[GameplayPrototypeModel.HerbIds.Length];
    private readonly Text[] workshopRecipes = new Text[PrototypePotionCatalog.Count];
    private readonly Button[] brewButtons = new Button[PrototypePotionCatalog.Count];
    private readonly Button[] sellButtons = new Button[PrototypePotionCatalog.Count];
    private GameObject completeWorkshop;
    private GameObject boosterOverlay;
    private Text boosterGold;
    private Text boosterFeedback;
    private readonly Text[] boosterLabels = new Text[PrototypeBoosterCatalog.Count];
    private readonly Button[] buyBoosterButtons = new Button[PrototypeBoosterCatalog.Count];
    private readonly Button[] useBoosterButtons = new Button[PrototypeBoosterCatalog.Count];
    private readonly Text[] reserveLabels = new Text[3];
    private readonly Button[] returnButtons = new Button[3];
    private readonly Button[] gameplayBoosterButtons = new Button[3];
    private readonly Text[] gameplayBoosterCounts = new Text[3];
    private Button trayFullUndo;
    private Button trayFullReserve;
    private Button trayFullShop;
    private GameObject trayFullActions;
    private GameObject settingsOverlay;
    private Text musicSetting;
    private Text sfxSetting;
    private RectTransform animationLayer;
    private CanvasGroup endFade;
    private bool turnAnimating;
    private Font font;
    private FigmaFlowPlayer figmaShell;
    private PrototypeArtCatalog art;
    private Sprite roundedSprite;
    private Texture2D roundedTexture;

    private static readonly Color Background = new Color(0.04f, 0.25f, 0.27f);
    private static readonly Color Panel = new Color(0.03f, 0.40f, 0.40f);
    private static readonly Color[] HerbColors =
    {
        new Color(0.45f, 0.80f, 0.65f),
        new Color(0.97f, 0.69f, 0.55f),
        new Color(0.57f, 0.72f, 0.98f),
        new Color(0.94f, 0.80f, 0.45f),
        new Color(0.75f, 0.57f, 0.92f),
        new Color(0.88f, 0.47f, 0.67f),
        new Color(0.98f, 0.88f, 0.50f),
        new Color(0.96f, 0.62f, 0.25f),
        new Color(0.80f, 0.55f, 0.35f),
        new Color(0.93f, 0.45f, 0.55f)
    };
    private static readonly string[] HerbArtKeys =
    {
        "ICO_H01_MoonMint", "ICO_H02_DawnFlower", "ICO_H03_CrystalDew",
        "ICO_H04_VitalRoot", "ICO_H05_EmberMushroom", "ICO_H06_NightBerry",
        "ICO_H08_Chamomile", "ICO_H09_Turmeric", "ICO_H10_Ginger", "ICO_H13_Rose"
    };

    private void Awake()
    {
#if UNITY_ANDROID || UNITY_IOS
        Screen.orientation = ScreenOrientation.Portrait;
#endif
        Application.targetFrameRate = 60;

        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        art = Resources.Load<PrototypeArtCatalog>("PrototypeArtCatalog");
        roundedSprite = CreateRoundedSprite();
        progress = PrototypeProgressStore.Load();
        audioManager = gameObject.AddComponent<PrototypeAudioManager>();
        visualEffects = gameObject.AddComponent<PrototypeVisualEffects>();
        audioManager.ApplySettings(progress);
        CreateEventSystem();
        LoadCurrentLevel();
        figmaShell = gameObject.AddComponent<FigmaFlowPlayer>();
        figmaShell.Initialize(this, progress);
    }

    private void OnDestroy()
    {
        if (roundedSprite != null) Destroy(roundedSprite);
        if (roundedTexture != null) Destroy(roundedTexture);
    }

    private void LoadCurrentLevel()
    {
        visualEffects.SetLayer(null);
        if (uiRoot != null)
        {
            uiRoot.SetActive(false);
            Destroy(uiRoot);
        }
        tileButtons.Clear();
        tileArt.Clear();
        tileDepth.Clear();

        if (progress.IsFinished)
        {
            CreateFinishedInterface();
            audioManager.SetMusicMode(PrototypeMusicMode.Workshop);
            return;
        }

        int levelId = progress.CurrentLevel;
        TextAsset data = levelId == 1 && levelJson != null
            ? levelJson
            : Resources.Load<TextAsset>("Levels/level_" + levelId.ToString("00"));
        if (data == null && levelId == 1)
            data = Resources.Load<TextAsset>("GameplayPrototypeLevel");
        if (data == null)
        {
            Debug.LogError("GameplayPrototype: missing level " + levelId + " JSON.");
            enabled = false;
            return;
        }

        try
        {
            model = new GameplayPrototypeModel(
                JsonUtility.FromJson<GameplayPrototypeLevelData>(data.text));
            if (model.LevelId != levelId)
                throw new ArgumentException("Level ID does not match resource name.");
            gameState = new GameStateManager(model, HasRescueOption);
        }
        catch (Exception error)
        {
            Debug.LogError("GameplayPrototype: invalid level " + levelId + ": " + error.Message);
            enabled = false;
            return;
        }

        CreateInterface();
        Refresh();
        lastAnnouncedState = PrototypeGameState.Playing;
        audioManager.SetMusicMode(PrototypeMusicMode.Gameplay);
    }

    public void ReturnToHome()
    {
        if (figmaShell != null) figmaShell.ShowHome();
    }

    public void SetMenuMusic(bool enabled)
    {
        ChangeAudioSettings(() => progress.SetMusicEnabled(enabled));
    }

    public void SetMenuSfx(bool enabled)
    {
        ChangeAudioSettings(() => progress.SetSfxEnabled(enabled));
    }

    public void OpenGameplaySettings()
    {
        if (figmaShell != null) figmaShell.ShowGameplaySettings();
    }

    public void SetGameplayVisible(bool visible)
    {
        if (uiRoot != null) uiRoot.SetActive(visible);
    }

    public IReadOnlyList<int> GetTrayHerbs() => model.Tray;
    public Sprite GetTrayTileSprite() => roundedSprite;
    public Sprite GetHerbSprite(int herb) =>
        herb >= 0 && herb < HerbArtKeys.Length && art != null
            ? art.Get(HerbArtKeys[herb]) : null;

    public void ContinueFromFlow() => Continue();

    public void RetryFromFlow()
    {
        if (gameState == null) return;
        gameState.Retry();
        visualEffects.Clear();
        lastAnnouncedState = PrototypeGameState.Playing;
        Refresh();
    }

    public void ResumeFromTrayFull() => Refresh();

    public void UseFigmaBooster(int index)
    {
        if (index < PrototypeBoosterCatalog.Count)
            TryGameplayBooster(index);
        else
            Debug.Log("Figma gameplay: Magic Match and Extra Slot await gameplay model support.");
    }

    private static void CreateEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null) return;
        var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
        go.AddComponent<InputSystemUIInputModule>();
#else
        go.AddComponent<StandaloneInputModule>();
#endif
    }

    private void CreateInterface()
    {
        var canvasGo = new GameObject("Gameplay UI", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        uiRoot = canvasGo;
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 21;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        var root = canvasGo.GetComponent<RectTransform>();
        Stretch(root);
        Image background = Image("Background", root, Background);
        Stretch(background.rectTransform);
        if (art != null && art.Get("BG_Gameplay_Master") is Sprite gameplayBackground)
        {
            background.sprite = gameplayBackground;
            background.color = Color.white;
        }
        Image dim = Image("Gameplay Contrast", root, new Color(.04f, .08f, .08f, .36f));
        Stretch(dim.rectTransform);
        dim.raycastTarget = false;

        RectTransform content = Rect("Safe Area", root);
        Stretch(content);
        ApplySafeArea(content);

        Image titleRim = RoundedImage("Level Rim", content, new Color(.98f, .78f, .36f));
        Place(titleRim.rectTransform, new Vector2(.25f, .905f), new Vector2(.75f, .975f));
        Image titleFace = RoundedImage("Level Face", titleRim.rectTransform,
            new Color(.14f, .56f, .54f));
        Place(titleFace.rectTransform, new Vector2(.015f, .08f), new Vector2(.985f, .92f));
        Text title = Label("Level", titleFace.rectTransform, 56,
            TextAnchor.MiddleCenter, Color.white);
        Stretch(title.rectTransform);
        title.text = "Level " + model.LevelId;

        Button settings = RoundedButton("Settings", content, new Color(.12f, .50f, .50f));
        Place(settings.GetComponent<RectTransform>(), new Vector2(0.83f, 0.913f),
            new Vector2(0.94f, 0.975f));
        Text settingsLabel = Label("Label", settings.GetComponent<RectTransform>(), 56,
            TextAnchor.MiddleCenter, Color.white);
        Stretch(settingsLabel.rectTransform);
        settingsLabel.text = "⚙";
        settings.onClick.AddListener(OpenGameplaySettings);

        levelSelectButton = RoundedButton("Back Home", content, new Color(.12f, .50f, .50f));
        Place(levelSelectButton.GetComponent<RectTransform>(),
            new Vector2(0.045f, 0.913f), new Vector2(0.155f, 0.975f));
        Text levelsLabel = Label("Label", levelSelectButton.GetComponent<RectTransform>(), 58,
            TextAnchor.MiddleCenter, Color.white);
        Stretch(levelsLabel.rectTransform);
        levelsLabel.text = "⬅";
        levelSelectButton.onClick.AddListener(ReturnToHome);

        boardCount = Label("Board Count", content, 30, TextAnchor.MiddleLeft, new Color(0.7f, 0.78f, 0.84f));
        Place(boardCount.rectTransform, new Vector2(0.06f, 0.82f), new Vector2(0.94f, 0.88f));
        boardCount.gameObject.SetActive(false);

        Image boardPanel = Image("Board Panel", content, Color.clear);
        boardPanel.raycastTarget = false;
        Place(boardPanel.rectTransform, new Vector2(0.02f, 0.345f), new Vector2(0.98f, 0.853f));
        board = Rect("Board", boardPanel.rectTransform);
        board.anchorMin = board.anchorMax = new Vector2(0.5f, 0.5f);
        board.pivot = new Vector2(0.5f, 0.5f);
        board.sizeDelta = new Vector2(950, 900);
        board.anchoredPosition = Vector2.zero;

        foreach (GameplayPrototypeModel.Tile tile in model.Tiles)
        {
            Image depth = RoundedImage(tile.Id + " Depth", board,
                new Color(.37f, .25f, .15f, .85f));
            depth.rectTransform.anchorMin = depth.rectTransform.anchorMax = new Vector2(.5f, .5f);
            depth.rectTransform.pivot = new Vector2(.5f, .5f);
            depth.rectTransform.sizeDelta = new Vector2(116, 124);
            depth.rectTransform.anchoredPosition = new Vector2(tile.X * .95f, tile.Y * .95f - 8f);
            depth.raycastTarget = false;
            tileDepth.Add(tile, depth);
            Button button = RoundedButton(tile.Id, board, new Color(1f, .94f, .78f));
            var rect = button.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(116, 116);
            rect.anchoredPosition = new Vector2(tile.X * .95f, tile.Y * .95f);
            Text label = Label("Herb", rect, 23, TextAnchor.MiddleCenter, Background);
            Stretch(label.rectTransform);
            label.text = GameplayPrototypeModel.HerbIds[tile.Herb].Replace(" ", "\n") + "\nL" + tile.Layer;
            Sprite herbSprite = art != null ? art.Get(HerbArtKeys[tile.Herb]) : null;
            if (herbSprite != null)
            {
                Image herbImage = Image("Herb Art", rect, Color.white);
                herbImage.sprite = herbSprite;
                herbImage.preserveAspect = true;
                herbImage.raycastTarget = false;
                Place(herbImage.rectTransform, new Vector2(.10f, .10f), new Vector2(.90f, .90f));
                tileArt.Add(tile, herbImage);
                label.gameObject.SetActive(false);
            }
            button.onClick.AddListener(() => Select(tile));
            tileButtons.Add(tile, button);
        }

        Image trayRim = RoundedImage("Tray Gold Rim", content, new Color(1f, .79f, .37f));
        Place(trayRim.rectTransform, new Vector2(.04f, .205f), new Vector2(.96f, .335f));
        trayRim.raycastTarget = false;
        Image trayFace = RoundedImage("Tray Teal Face", trayRim.rectTransform,
            new Color(.05f, .42f, .42f));
        Place(trayFace.rectTransform, new Vector2(.014f, .08f), new Vector2(.986f, .92f));
        trayFace.raycastTarget = false;
        trayTitle = Label("Tray Title", content, 27, TextAnchor.MiddleLeft, Color.white);
        Place(trayTitle.rectTransform, new Vector2(0.07f, 0.34f), new Vector2(0.93f, 0.375f));
        trayTitle.gameObject.SetActive(false);

        for (int i = 0; i < slotImages.Length; i++)
        {
            // Align each live tile with its illustrated empty slot in the Figma tray.
            float left = 0.090f + i * 0.122f;
            Image slot = RoundedImage("Slot " + (i + 1), content,
                new Color(.08f, .32f, .33f));
            Place(slot.rectTransform, new Vector2(left, 0.241f),
                new Vector2(left + 0.106f, 0.306f));
            slot.raycastTarget = false;
            Text label = Label("Herb", slot.rectTransform, 20, TextAnchor.MiddleCenter, Color.white);
            Stretch(label.rectTransform);
            Image herbArt = Image("Herb Art", slot.rectTransform, Color.white);
            Place(herbArt.rectTransform, new Vector2(.10f, .10f), new Vector2(.90f, .90f));
            herbArt.preserveAspect = true;
            herbArt.raycastTarget = false;
            herbArt.gameObject.SetActive(false);
            slotImages[i] = slot;
            slotLabels[i] = label;
            slotArt[i] = herbArt;
        }

        Text gathered = Label("Gathered Title", content, 30, TextAnchor.MiddleLeft, Color.white);
        Place(gathered.rectTransform, new Vector2(0.06f, 0.165f), new Vector2(0.94f, 0.17f));
        gathered.text = "HERBS GATHERED THIS LEVEL";
        gathered.gameObject.SetActive(false);

        for (int i = 0; i < collectedLabels.Length; i++)
        {
            Text label = Label("Collected " + i, content, 21, TextAnchor.MiddleLeft, HerbColors[i]);
            int column = i % 3;
            int row = i / 3;
            float bottom = row == 0 ? 0.145f : 0.11f;
            Place(label.rectTransform, new Vector2(0.06f + column * 0.30f, bottom),
                new Vector2(0.34f + column * 0.30f, bottom + 0.035f));
            collectedLabels[i] = label;
            label.gameObject.SetActive(false);
        }

        gameplayBoosterButtons[0] = GameplayBoosterButton("Undo", content,
            new Vector2(0.045f, 0.075f), new Vector2(0.205f, 0.19f), "↶",
            () => TryGameplayBooster(PrototypeBoosterCatalog.Undo));
        gameplayBoosterButtons[1] = GameplayBoosterButton("Shuffle", content,
            new Vector2(0.23f, 0.075f), new Vector2(0.39f, 0.19f), "⤨",
            () => TryGameplayBooster(PrototypeBoosterCatalog.Shuffle));
        gameplayBoosterButtons[2] = GameplayBoosterButton("Reserve", content,
            new Vector2(0.415f, 0.075f), new Vector2(0.575f, 0.19f), "↥",
            () => TryGameplayBooster(PrototypeBoosterCatalog.Reserve));
        for (int i = 0; i < gameplayBoosterCounts.Length; i++)
            gameplayBoosterCounts[i] = gameplayBoosterButtons[i].transform
                .Find("Count").GetComponent<Text>();
        GameplayBoosterButton("Locked Booster 1", content,
            new Vector2(0.60f, 0.075f), new Vector2(0.76f, 0.19f), "✦", OpenBoosters);
        GameplayBoosterButton("Locked Booster 2", content,
            new Vector2(0.785f, 0.075f), new Vector2(0.945f, 0.19f), "+1", OpenBoosters);

        CreateLevelSelectOverlay(content);
        CreateEndOverlay(content);
        CreateWorkshopOverlay(content);
        CreateBoosterOverlay(content);
        CreateSettingsOverlay(content);
        CreateAnimationLayer(content);
        CreateEffectsLayer(content);

        // The Figma screen supplies the background, HUD, tray and booster art.
        background.gameObject.SetActive(false);
        dim.gameObject.SetActive(false);
        titleRim.gameObject.SetActive(false);
        settings.gameObject.SetActive(false);
        levelSelectButton.gameObject.SetActive(false);
        trayRim.gameObject.SetActive(false);
        foreach (Image slot in slotImages)
            slot.gameObject.SetActive(false);
        foreach (Text slotLabel in slotLabels)
            slotLabel.gameObject.SetActive(false);
        foreach (Button booster in gameplayBoosterButtons)
            booster.gameObject.SetActive(false);
        content.Find("Locked Booster 1").gameObject.SetActive(false);
        content.Find("Locked Booster 2").gameObject.SetActive(false);
    }

    private void CreateLevelSelectOverlay(RectTransform parent)
    {
        Image shade = Image("Level Select Overlay", parent, new Color(0.02f, 0.04f, 0.06f, 0.88f));
        Stretch(shade.rectTransform);
        levelSelectOverlay = shade.gameObject;
        Image panel = Image("Level Select", shade.rectTransform, Panel);
        Place(panel.rectTransform, new Vector2(0.08f, 0.16f), new Vector2(0.92f, 0.84f));
        Text heading = Label("Heading", panel.rectTransform, 48, TextAnchor.MiddleCenter, Color.white);
        Place(heading.rectTransform, new Vector2(0.08f, 0.85f), new Vector2(0.92f, 0.96f));
        heading.text = "LEVEL SELECT";

        for (int level = 1; level <= PrototypeProgress.FinalLevel; level++)
        {
            int row = (level - 1) / 2;
            int column = (level - 1) % 2;
            float top = 0.82f - row * 0.12f;
            Text label = Label("Level " + level, panel.rectTransform, 29,
                TextAnchor.MiddleCenter, progress.CanPlay(level) ? HerbColors[0] : Color.white);
            Place(label.rectTransform, new Vector2(0.08f + column * 0.43f, top - 0.10f),
                new Vector2(0.49f + column * 0.43f, top));
            string status = progress.IsCompleted(level) ? "DONE" :
                progress.CanPlay(level) ? "CURRENT" : "LOCKED";
            label.text = "LEVEL " + level + "\n" + status;
        }

        Button close = Button("Play Current Level", panel.rectTransform, HerbColors[0]);
        Place(close.GetComponent<RectTransform>(), new Vector2(0.10f, 0.07f), new Vector2(0.90f, 0.18f));
        Text closeLabel = Label("Label", close.GetComponent<RectTransform>(), 32,
            TextAnchor.MiddleCenter, Background);
        Stretch(closeLabel.rectTransform);
        closeLabel.text = "PLAY LEVEL " + progress.CurrentLevel;
        close.onClick.AddListener(() => levelSelectOverlay.SetActive(false));
        levelSelectOverlay.SetActive(false);
    }

    private void CreateFinishedInterface()
    {
        var canvasGo = new GameObject("Prototype Complete UI", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        uiRoot = canvasGo;
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform root = canvasGo.GetComponent<RectTransform>();
        Stretch(root);
        Image background = Image("Background", root, Background);
        Stretch(background.rectTransform);
        Text title = Label("Final Title", root, 64, TextAnchor.MiddleCenter, Color.white);
        Place(title.rectTransform, new Vector2(0.08f, 0.52f), new Vector2(0.92f, 0.66f));
        title.text = "PROTOTYPE COMPLETE";
        Text details = Label("Final Details", root, 32, TextAnchor.MiddleCenter,
            new Color(0.77f, 0.84f, 0.88f));
        Place(details.rectTransform, new Vector2(0.10f, 0.38f), new Vector2(0.90f, 0.51f));
        details.text = "All 10 levels completed";

        Button workshop = Button("Workshop", root, HerbColors[0]);
        Place(workshop.GetComponent<RectTransform>(), new Vector2(0.12f, 0.26f), new Vector2(0.48f, 0.34f));
        Text workshopLabel = Label("Label", workshop.GetComponent<RectTransform>(), 34,
            TextAnchor.MiddleCenter, Background);
        Stretch(workshopLabel.rectTransform);
        workshopLabel.text = "OPEN WORKSHOP";
        workshop.onClick.AddListener(OpenWorkshop);
        Button boosters = Button("Boosters", root, Panel);
        Place(boosters.GetComponent<RectTransform>(), new Vector2(0.52f, 0.26f), new Vector2(0.88f, 0.34f));
        Text boostersLabel = Label("Label", boosters.GetComponent<RectTransform>(), 28,
            TextAnchor.MiddleCenter, Color.white);
        Stretch(boostersLabel.rectTransform);
        boostersLabel.text = "BOOSTERS";
        boosters.onClick.AddListener(OpenBoosters);
        ActionButton("Sound Settings", root, Panel,
            new Vector2(0.28f, 0.15f), new Vector2(0.72f, 0.23f),
            "SOUND SETTINGS", OpenSettings);
        CreateWorkshopOverlay(root);
        CreateBoosterOverlay(root);
        CreateSettingsOverlay(root);
        CreateEffectsLayer(root);
    }

    private void CreateWorkshopOverlay(RectTransform parent)
    {
        Image shade = Image("Workshop Overlay", parent, new Color(0.02f, 0.04f, 0.06f, 0.90f));
        Stretch(shade.rectTransform);
        workshopOverlay = shade.gameObject;
        Image panel = Image("Workshop Panel", shade.rectTransform, Panel);
        Place(panel.rectTransform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f));

        Text title = Label("Workshop Title", panel.rectTransform, 44, TextAnchor.MiddleLeft, Color.white);
        Place(title.rectTransform, new Vector2(0.04f, 0.92f), new Vector2(0.55f, 0.98f));
        title.text = "WORKSHOP";
        workshopGold = Label("Gold", panel.rectTransform, 30, TextAnchor.MiddleRight, HerbColors[3]);
        Place(workshopGold.rectTransform, new Vector2(0.56f, 0.91f), new Vector2(0.96f, 0.98f));

        for (int i = 0; i < workshopHerbs.Length; i++)
        {
            int column = i % 3;
            int row = i / 3;
            float top = 0.89f - row * 0.04f;
            workshopHerbs[i] = Label("Herb " + i, panel.rectTransform, 22,
                TextAnchor.MiddleLeft, HerbColors[i]);
            Place(workshopHerbs[i].rectTransform,
                new Vector2(0.04f + column * 0.31f, top - 0.04f),
                new Vector2(0.34f + column * 0.31f, top));
        }
        for (int i = 0; i < PrototypePotionCatalog.Count; i++)
        {
            int recipe = i;
            float top = 0.725f - i * 0.057f;
            Image row = Image("Recipe " + i, panel.rectTransform, Background);
            Place(row.rectTransform, new Vector2(0.04f, top - 0.052f), new Vector2(0.96f, top));

            workshopRecipes[i] = Label("Recipe Details", row.rectTransform, 23,
                TextAnchor.MiddleLeft, Color.white);
            Place(workshopRecipes[i].rectTransform, new Vector2(0.03f, 0.06f),
                new Vector2(0.54f, 0.94f));

            Button brew = Button("Brew", row.rectTransform, HerbColors[0]);
            Place(brew.GetComponent<RectTransform>(), new Vector2(0.56f, 0.20f),
                new Vector2(0.74f, 0.80f));
            Text brewLabel = Label("Label", brew.GetComponent<RectTransform>(), 22,
                TextAnchor.MiddleCenter, Background);
            Stretch(brewLabel.rectTransform);
            brewLabel.text = "BREW";
            brew.onClick.AddListener(() => BrewPotion(recipe));
            brewButtons[i] = brew;

            Button sell = Button("Sell", row.rectTransform, HerbColors[3]);
            Place(sell.GetComponent<RectTransform>(), new Vector2(0.77f, 0.20f),
                new Vector2(0.95f, 0.80f));
            Text sellLabel = Label("Label", sell.GetComponent<RectTransform>(), 22,
                TextAnchor.MiddleCenter, Background);
            Stretch(sellLabel.rectTransform);
            sellLabel.text = "SELL";
            sell.onClick.AddListener(() => SellPotion(recipe));
            sellButtons[i] = sell;
        }

        workshopFeedback = Label("Workshop Feedback", panel.rectTransform, 23,
            TextAnchor.MiddleCenter, Color.white);
        Place(workshopFeedback.rectTransform, new Vector2(0.05f, 0.105f), new Vector2(0.95f, 0.145f));

        Button close = Button("Close Workshop", panel.rectTransform, HerbColors[2]);
        Place(close.GetComponent<RectTransform>(), new Vector2(0.10f, 0.025f), new Vector2(0.90f, 0.095f));
        Text closeLabel = Label("Label", close.GetComponent<RectTransform>(), 28,
            TextAnchor.MiddleCenter, Background);
        Stretch(closeLabel.rectTransform);
        closeLabel.text = "CLOSE";
        close.onClick.AddListener(CloseWorkshop);
        workshopOverlay.SetActive(false);
        RefreshWorkshop();
    }

    private void OpenWorkshop()
    {
        if (workshopOverlay == null) return;
        workshopFeedback.text = string.Empty;
        RefreshWorkshop();
        workshopOverlay.SetActive(true);
        audioManager.SetMusicMode(PrototypeMusicMode.Workshop);
    }

    private void CloseWorkshop()
    {
        workshopOverlay.SetActive(false);
        audioManager.SetMusicMode(progress.IsFinished
            ? PrototypeMusicMode.Workshop : PrototypeMusicMode.Gameplay);
    }

    private void BrewPotion(int recipe)
    {
        if (!progress.Brew(recipe)) return;
        PrototypeProgressStore.Save(progress);
        audioManager.Play(PrototypeSound.Brew);
        visualEffects.Burst(brewButtons[recipe].GetComponent<RectTransform>(),
            HerbColors[recipe % HerbColors.Length], 12);
        workshopFeedback.text = "Brewed " + PrototypePotionCatalog.Get(recipe).Name;
        RefreshWorkshop();
    }

    private void SellPotion(int recipe)
    {
        if (!progress.Sell(recipe)) return;
        PrototypeProgressStore.Save(progress);
        audioManager.Play(PrototypeSound.Sell);
        visualEffects.Burst(sellButtons[recipe].GetComponent<RectTransform>(),
            HerbColors[3], 10);
        workshopFeedback.text = "Sold for " + PrototypePotionCatalog.Get(recipe).SellGold + " Gold";
        RefreshWorkshop();
    }

    private void RefreshWorkshop()
    {
        workshopGold.text = "GOLD  " + progress.Gold;
        for (int i = 0; i < workshopHerbs.Length; i++)
        {
            PrototypeHerbCatalog.Herb herb = PrototypeHerbCatalog.Get(i);
            workshopHerbs[i].text = progress.IsHerbUnlocked(i)
                ? herb.Name + "  " + progress.HerbQuantity(i)
                : herb.Name + "\nLOCKED · LEVEL " + herb.UnlockLevel;
        }

        for (int i = 0; i < PrototypePotionCatalog.Count; i++)
        {
            PrototypePotionCatalog.Recipe recipe = PrototypePotionCatalog.Get(i);
            bool unlocked = progress.IsRecipeUnlocked(i);
            int[] missing = progress.MissingHerbs(i);
            string detail = unlocked ? IngredientSummary(recipe.Ingredients) :
                "Unlock at Level " + recipe.UnlockLevel;
            if (unlocked)
            {
                bool needsHerbs = false;
                foreach (int count in missing)
                    if (count > 0) needsHerbs = true;
                if (needsHerbs) detail = "Need " + IngredientSummary(missing);
            }
            workshopRecipes[i].text = recipe.Name + "  x" + progress.PotionQuantity(i) +
                "\n" + detail + "  ·  " + recipe.SellGold + " Gold";
            brewButtons[i].interactable = progress.CanBrew(i);
            sellButtons[i].interactable = progress.CanSell(i);
        }
    }

    private static string IngredientSummary(int[] quantities)
    {
        string[] shortNames =
        {
            "Mint", "Flower", "Dew", "Root", "Mushroom", "Berry",
            "Chamomile", "Turmeric", "Ginger", "Rose"
        };
        string result = string.Empty;
        for (int i = 0; i < quantities.Length; i++)
        {
            if (quantities[i] <= 0) continue;
            if (result.Length > 0) result += "  ";
            result += shortNames[i] + "×" + quantities[i];
        }
        return result;
    }

    private void CreateSettingsOverlay(RectTransform parent)
    {
        Image shade = Image("Sound Settings Overlay", parent,
            new Color(0.02f, 0.04f, 0.06f, 0.90f));
        Stretch(shade.rectTransform);
        settingsOverlay = shade.gameObject;
        Image panel = Image("Sound Settings Panel", shade.rectTransform, Panel);
        Place(panel.rectTransform, new Vector2(0.10f, 0.30f), new Vector2(0.90f, 0.70f));
        Text title = Label("Title", panel.rectTransform, 43,
            TextAnchor.MiddleCenter, Color.white);
        Place(title.rectTransform, new Vector2(0.04f, 0.82f), new Vector2(0.96f, 0.96f));
        title.text = "SOUND SETTINGS";

        musicSetting = Label("Music Status", panel.rectTransform, 28,
            TextAnchor.MiddleLeft, Color.white);
        Place(musicSetting.rectTransform, new Vector2(0.05f, 0.59f),
            new Vector2(0.38f, 0.75f));
        ActionButton("Toggle Music", panel.rectTransform, HerbColors[0],
            new Vector2(0.39f, 0.60f), new Vector2(0.62f, 0.74f), "TOGGLE",
            () => ChangeAudioSettings(() => progress.SetMusicEnabled(!progress.MusicEnabled)));
        ActionButton("Music Down", panel.rectTransform, Background,
            new Vector2(0.64f, 0.60f), new Vector2(0.73f, 0.74f), "−",
            () => ChangeAudioSettings(() => progress.SetMusicVolume(progress.MusicVolume - 0.1f)));
        ActionButton("Music Up", panel.rectTransform, Background,
            new Vector2(0.84f, 0.60f), new Vector2(0.93f, 0.74f), "+",
            () => ChangeAudioSettings(() => progress.SetMusicVolume(progress.MusicVolume + 0.1f)));
        Text musicVolume = Label("Music Volume", panel.rectTransform, 25,
            TextAnchor.MiddleCenter, Color.white);
        Place(musicVolume.rectTransform, new Vector2(0.74f, 0.60f),
            new Vector2(0.83f, 0.74f));
        musicVolume.text = "%";

        sfxSetting = Label("SFX Status", panel.rectTransform, 28,
            TextAnchor.MiddleLeft, Color.white);
        Place(sfxSetting.rectTransform, new Vector2(0.05f, 0.35f),
            new Vector2(0.38f, 0.51f));
        ActionButton("Toggle SFX", panel.rectTransform, HerbColors[2],
            new Vector2(0.39f, 0.36f), new Vector2(0.62f, 0.50f), "TOGGLE",
            () => ChangeAudioSettings(() => progress.SetSfxEnabled(!progress.SfxEnabled)));
        ActionButton("SFX Down", panel.rectTransform, Background,
            new Vector2(0.64f, 0.36f), new Vector2(0.73f, 0.50f), "−",
            () => ChangeAudioSettings(() => progress.SetSfxVolume(progress.SfxVolume - 0.1f)));
        ActionButton("SFX Up", panel.rectTransform, Background,
            new Vector2(0.84f, 0.36f), new Vector2(0.93f, 0.50f), "+",
            () => ChangeAudioSettings(() => progress.SetSfxVolume(progress.SfxVolume + 0.1f)));
        Text sfxVolume = Label("SFX Volume", panel.rectTransform, 25,
            TextAnchor.MiddleCenter, Color.white);
        Place(sfxVolume.rectTransform, new Vector2(0.74f, 0.36f),
            new Vector2(0.83f, 0.50f));
        sfxVolume.text = "%";

        ActionButton("Close Sound Settings", panel.rectTransform, HerbColors[1],
            new Vector2(0.14f, 0.08f), new Vector2(0.86f, 0.22f), "CLOSE",
            () => settingsOverlay.SetActive(false));
        settingsOverlay.SetActive(false);
        RefreshSettings();
    }

    private void OpenSettings()
    {
        RefreshSettings();
        settingsOverlay.SetActive(true);
    }

    private void ChangeAudioSettings(Action change)
    {
        change();
        audioManager.ApplySettings(progress);
        PrototypeProgressStore.Save(progress);
        RefreshSettings();
    }

    private void RefreshSettings()
    {
        musicSetting.text = "MUSIC  " + (progress.MusicEnabled ? "ON" : "OFF") +
            "\n" + Mathf.RoundToInt(progress.MusicVolume * 100f) + "%";
        sfxSetting.text = "SFX  " + (progress.SfxEnabled ? "ON" : "OFF") +
            "\n" + Mathf.RoundToInt(progress.SfxVolume * 100f) + "%";
    }

    private void CreateBoosterOverlay(RectTransform parent)
    {
        Image shade = Image("Booster Overlay", parent, new Color(0.02f, 0.04f, 0.06f, 0.90f));
        Stretch(shade.rectTransform);
        boosterOverlay = shade.gameObject;
        Image panel = Image("Booster Panel", shade.rectTransform, Panel);
        Place(panel.rectTransform, new Vector2(0.06f, 0.17f), new Vector2(0.94f, 0.83f));

        Text title = Label("Booster Title", panel.rectTransform, 43, TextAnchor.MiddleLeft, Color.white);
        Place(title.rectTransform, new Vector2(0.04f, 0.90f), new Vector2(0.56f, 0.98f));
        title.text = "BOOSTERS";
        boosterGold = Label("Gold", panel.rectTransform, 29, TextAnchor.MiddleRight, HerbColors[3]);
        Place(boosterGold.rectTransform, new Vector2(0.57f, 0.90f), new Vector2(0.96f, 0.98f));

        for (int i = 0; i < PrototypeBoosterCatalog.Count; i++)
        {
            int booster = i;
            float top = 0.86f - i * 0.18f;
            Image row = Image("Booster " + i, panel.rectTransform, Background);
            Place(row.rectTransform, new Vector2(0.04f, top - 0.17f), new Vector2(0.96f, top));
            boosterLabels[i] = Label("Details", row.rectTransform, 23,
                TextAnchor.MiddleLeft, Color.white);
            Place(boosterLabels[i].rectTransform, new Vector2(0.03f, 0.07f),
                new Vector2(0.54f, 0.93f));

            buyBoosterButtons[i] = ActionButton("Buy", row.rectTransform, HerbColors[3],
                new Vector2(0.56f, 0.20f), new Vector2(0.74f, 0.80f), "BUY",
                () => BuyBooster(booster));
            useBoosterButtons[i] = ActionButton("Use", row.rectTransform, HerbColors[0],
                new Vector2(0.77f, 0.20f), new Vector2(0.95f, 0.80f), "USE",
                () => UseBooster(booster));
        }

        Text reserveTitle = Label("Reserve Title", panel.rectTransform, 27,
            TextAnchor.MiddleLeft, Color.white);
        Place(reserveTitle.rectTransform, new Vector2(0.04f, 0.25f), new Vector2(0.96f, 0.31f));
        reserveTitle.text = "RESERVE · TAP A TILE TO RETURN";
        for (int i = 0; i < returnButtons.Length; i++)
        {
            int index = i;
            returnButtons[i] = ActionButton("Return " + i, panel.rectTransform, HerbColors[2],
                new Vector2(0.04f + i * 0.31f, 0.15f),
                new Vector2(0.33f + i * 0.31f, 0.24f), "·",
                () => ReturnReserved(index));
            reserveLabels[i] = returnButtons[i].GetComponentInChildren<Text>();
        }

        boosterFeedback = Label("Booster Feedback", panel.rectTransform, 23,
            TextAnchor.MiddleCenter, Color.white);
        Place(boosterFeedback.rectTransform, new Vector2(0.05f, 0.10f), new Vector2(0.95f, 0.15f));
        ActionButton("Close Boosters", panel.rectTransform, HerbColors[2],
            new Vector2(0.10f, 0.025f), new Vector2(0.90f, 0.095f), "CLOSE",
            () => boosterOverlay.SetActive(false));
        boosterOverlay.SetActive(false);
        RefreshBoosters();
    }

    private void OpenBoosters()
    {
        if (boosterOverlay == null) return;
        boosterFeedback.text = string.Empty;
        RefreshBoosters();
        boosterOverlay.SetActive(true);
    }

    private void RefreshBoosters()
    {
        boosterGold.text = "GOLD  " + progress.Gold;
        for (int i = 0; i < PrototypeBoosterCatalog.Count; i++)
        {
            PrototypeBoosterCatalog.Booster item = PrototypeBoosterCatalog.Get(i);
            boosterLabels[i].text = item.Name + "  x" + progress.BoosterQuantity(i) +
                "\n" + (progress.IsBoosterUnlocked(i)
                    ? item.Description + " · " + item.Price + " Gold"
                    : "Unlock at Level " + item.UnlockLevel);
            buyBoosterButtons[i].interactable = !progress.IsFinished && progress.CanBuyBooster(i);
            useBoosterButtons[i].interactable = progress.CanUseBooster(i) && CanUseEffect(i);
        }
        for (int i = 0; i < returnButtons.Length; i++)
        {
            bool filled = model != null && i < model.ReservedTiles.Count;
            reserveLabels[i].text = filled
                ? GameplayPrototypeModel.HerbIds[model.ReservedTiles[i].Herb].Replace(" ", "\n")
                : "·";
            returnButtons[i].interactable = filled && gameState != null &&
                gameState.State == PrototypeGameState.Playing &&
                model.Tray.Count < GameplayPrototypeModel.TrayCapacity;
        }
    }

    private void BuyBooster(int booster)
    {
        if (!progress.BuyBooster(booster)) return;
        PrototypeProgressStore.Save(progress);
        audioManager.Play(PrototypeSound.Buy);
        visualEffects.Burst(buyBoosterButtons[booster].GetComponent<RectTransform>(),
            HerbColors[3], 8);
        boosterFeedback.text = "Bought " + PrototypeBoosterCatalog.Get(booster).Name;
        RefreshBoosters();
        RefreshWorkshop();
        if (gameState != null && !progress.IsFinished) Refresh();
    }

    private void UseBooster(int booster)
    {
        if (!progress.CanUseBooster(booster) || !CanUseEffect(booster)) return;
        bool fromShop = boosterOverlay.activeSelf;
        bool used = booster == PrototypeBoosterCatalog.Undo ? gameState.TryUndo() :
            booster == PrototypeBoosterCatalog.Shuffle ? gameState.TryShuffle(shuffleRandom) :
            gameState.TryReserve();
        if (!used) return;
        progress.UseBooster(booster);
        PrototypeProgressStore.Save(progress);
        audioManager.Play(booster == PrototypeBoosterCatalog.Undo ? PrototypeSound.Undo :
            booster == PrototypeBoosterCatalog.Shuffle ? PrototypeSound.Shuffle :
            PrototypeSound.Reserve);
        RectTransform effectTarget = fromShop
            ? useBoosterButtons[booster].GetComponent<RectTransform>()
            : (booster == PrototypeBoosterCatalog.Undo ? trayFullUndo : trayFullReserve)
                .GetComponent<RectTransform>();
        visualEffects.Burst(effectTarget, HerbColors[booster], 11);
        boosterFeedback.text = "Used " + PrototypeBoosterCatalog.Get(booster).Name;
        ApplyTurnResult();
        RefreshBoosters();
        RefreshWorkshop();
    }

    private void TryGameplayBooster(int booster)
    {
        if (!progress.CanUseBooster(booster) || !CanUseEffect(booster))
        {
            OpenBoosters();
            return;
        }
        UseBooster(booster);
    }

    private void ReturnReserved(int index)
    {
        if (gameState == null || index < 0 || index >= model.ReservedTiles.Count) return;
        int herb = model.ReservedTiles[index].Herb;
        int matchesBefore = model.Collected[herb];
        if (!gameState.TryReturnReserved(index)) return;
        audioManager.Play(model.Collected[herb] > matchesBefore
            ? PrototypeSound.Match : PrototypeSound.TileSelect);
        visualEffects.Burst(returnButtons[index].GetComponent<RectTransform>(),
            HerbColors[herb], model.Collected[herb] > matchesBefore ? 12 : 6);
        boosterFeedback.text = "Returned a Reserved tile";
        ApplyTurnResult();
        RefreshBoosters();
    }

    private bool CanUseEffect(int booster)
    {
        if (model == null || gameState == null) return false;
        bool playing = gameState.State == PrototypeGameState.Playing;
        bool trayFull = gameState.State == PrototypeGameState.TrayFull;
        if (booster == PrototypeBoosterCatalog.Undo)
            return (playing || trayFull) && model.CanUndo;
        if (booster == PrototypeBoosterCatalog.Shuffle)
            return playing && model.CanShuffle;
        if (booster == PrototypeBoosterCatalog.Reserve)
            return (playing || trayFull) && model.CanReserve;
        return false;
    }

    private bool HasRescueOption()
    {
        return model != null &&
            ((model.CanUndo && (progress.CanUseBooster(PrototypeBoosterCatalog.Undo) ||
                progress.CanBuyBooster(PrototypeBoosterCatalog.Undo))) ||
             (model.CanReserve && (progress.CanUseBooster(PrototypeBoosterCatalog.Reserve) ||
                progress.CanBuyBooster(PrototypeBoosterCatalog.Reserve))));
    }

    private void DeclineRescue()
    {
        if (gameState == null) return;
        gameState.DeclineRescue();
        ApplyTurnResult();
    }

    private void CreateEndOverlay(RectTransform parent)
    {
        Image shade = Image("End Overlay", parent, new Color(0.02f, 0.04f, 0.06f, 0.82f));
        Stretch(shade.rectTransform);
        endOverlay = shade.gameObject;
        endFade = endOverlay.AddComponent<CanvasGroup>();

        Image popup = Image("Result Popup", shade.rectTransform, new Color(1f, 0.91f, 0.73f));
        Place(popup.rectTransform, new Vector2(0.07f, 0.23f), new Vector2(0.93f, 0.77f));

        endTitle = Label("Result Title", popup.rectTransform, 54, TextAnchor.MiddleCenter, Background);
        Place(endTitle.rectTransform, new Vector2(0.06f, 0.78f), new Vector2(0.94f, 0.96f));
        endDetails = Label("Result Details", popup.rectTransform, 30, TextAnchor.MiddleCenter,
            Background);
        Place(endDetails.rectTransform, new Vector2(0.08f, 0.34f), new Vector2(0.92f, 0.75f));

        ActionButton("Close Result", popup.rectTransform, new Color(0.79f, 0.18f, 0.17f),
            new Vector2(0.86f, 0.87f), new Vector2(0.98f, 0.99f), "X", ReturnToHome);

        Button retry = Button("Retry", popup.rectTransform, HerbColors[0]);
        Place(retry.GetComponent<RectTransform>(), new Vector2(0.12f, 0.10f), new Vector2(0.88f, 0.28f));
        Text retryLabel = Label("Label", retry.GetComponent<RectTransform>(), 34,
            TextAnchor.MiddleCenter, Background);
        Stretch(retryLabel.rectTransform);
        retryLabel.text = "RETRY";
        retry.onClick.AddListener(Retry);

        Button workshop = Button("Workshop", popup.rectTransform, HerbColors[1]);
        Place(workshop.GetComponent<RectTransform>(), new Vector2(0.12f, 0.10f), new Vector2(0.88f, 0.28f));
        Text workshopLabel = Label("Label", workshop.GetComponent<RectTransform>(), 28,
            TextAnchor.MiddleCenter, Background);
        Stretch(workshopLabel.rectTransform);
        workshopLabel.text = "WORKSHOP";
        workshop.onClick.AddListener(OpenWorkshop);
        completeWorkshop = workshop.gameObject;

        RectTransform fullActions = Rect("Tray Full Actions", popup.rectTransform);
        Stretch(fullActions);
        trayFullActions = fullActions.gameObject;
        trayFullUndo = ActionButton("Use Undo", fullActions, HerbColors[0],
            new Vector2(0.09f, 0.31f), new Vector2(0.48f, 0.48f), "USE UNDO",
            () => UseBooster(PrototypeBoosterCatalog.Undo));
        trayFullReserve = ActionButton("Use Reserve", fullActions, HerbColors[2],
            new Vector2(0.52f, 0.31f), new Vector2(0.91f, 0.48f), "USE RESERVE",
            () => UseBooster(PrototypeBoosterCatalog.Reserve));
        trayFullShop = ActionButton("Booster Shop", fullActions, HerbColors[3],
            new Vector2(0.09f, 0.10f), new Vector2(0.48f, 0.27f), "SHOP", OpenBoosters);
        ActionButton("Give Up", fullActions, Panel,
            new Vector2(0.52f, 0.10f), new Vector2(0.91f, 0.27f), "GIVE UP", DeclineRescue);

        Button continueButton = Button("Continue", popup.rectTransform, HerbColors[2]);
        Place(continueButton.GetComponent<RectTransform>(), new Vector2(0.12f, 0.10f), new Vector2(0.88f, 0.28f));
        Text continueLabel = Label("Label", continueButton.GetComponent<RectTransform>(), 34,
            TextAnchor.MiddleCenter, Background);
        Stretch(continueLabel.rectTransform);
        continueLabel.text = "CONTINUE";
        continueButton.onClick.AddListener(Continue);

        retry.gameObject.name = "Retry";
        continueButton.gameObject.name = "Complete Continue";
        failedRetry = retry.gameObject;
        completeContinue = continueButton.gameObject;

        endOverlay.SetActive(false);
    }

    private GameObject failedRetry;
    private GameObject completeContinue;

    private Sprite CreateRoundedSprite()
    {
        const int size = 64;
        const float radius = 13f;
        roundedTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        roundedTexture.name = "Gameplay Rounded UI";
        roundedTexture.filterMode = FilterMode.Bilinear;
        roundedTexture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(Mathf.Abs(x - 31.5f) - (31.5f - radius), 0f);
                float dy = Mathf.Max(Mathf.Abs(y - 31.5f) - (31.5f - radius), 0f);
                float alpha = Mathf.Clamp01(radius + .5f - Mathf.Sqrt(dx * dx + dy * dy));
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        roundedTexture.SetPixels(pixels);
        roundedTexture.Apply();
        return Sprite.Create(roundedTexture, new Rect(0, 0, size, size),
            new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect,
            new Vector4(16, 16, 16, 16));
    }

    private Image RoundedImage(string name, Transform parent, Color color)
    {
        Image image = Image(name, parent, color);
        image.sprite = roundedSprite;
        image.type = UnityEngine.UI.Image.Type.Sliced;
        return image;
    }

    private Button RoundedButton(string name, Transform parent, Color color)
    {
        Image image = RoundedImage(name, parent, color);
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        return button;
    }

    private Button GameplayBoosterButton(string name, RectTransform parent,
        Vector2 min, Vector2 max, string symbol, Action action)
    {
        string key = name == "Locked Booster 1" ? "Booster_Hint" :
            name == "Locked Booster 2" ? "Booster_ExtraSlot" : "Booster_" + name;
        Sprite sprite = art != null ? art.Get(key) : null;
        Image face = sprite != null ? Image(name, parent, Color.white) :
            RoundedImage(name, parent, new Color(.10f, .52f, .52f));
        Place(face.rectTransform, min, max);
        if (sprite != null)
        {
            face.sprite = sprite;
            face.preserveAspect = true;
        }
        Button button = face.gameObject.AddComponent<Button>();
        button.targetGraphic = face;
        if (sprite == null)
        {
            Text icon = Label("Icon", face.rectTransform, 72,
                TextAnchor.MiddleCenter, Color.white);
            Stretch(icon.rectTransform);
            icon.text = symbol;
        }
        Image badge = RoundedImage("Count Badge", face.rectTransform,
            new Color(.84f, .30f, .29f));
        Place(badge.rectTransform, new Vector2(.67f, .72f), new Vector2(.97f, .98f));
        badge.raycastTarget = false;
        Text count = Label("Count", face.rectTransform, 30, TextAnchor.MiddleCenter, Color.white);
        Place(count.rectTransform, new Vector2(.67f, .72f), new Vector2(.97f, .98f));
        count.text = "3";
        button.onClick.AddListener(() => action());
        return button;
    }

    private Button ActionButton(string name, RectTransform parent, Color color,
        Vector2 min, Vector2 max, string caption, Action action)
    {
        Button button = Button(name, parent, color);
        Place(button.GetComponent<RectTransform>(), min, max);
        Text label = Label("Label", button.GetComponent<RectTransform>(), 25,
            TextAnchor.MiddleCenter, Color.white);
        Stretch(label.rectTransform);
        label.text = caption;
        button.onClick.AddListener(() => action());
        return button;
    }

    private void Select(GameplayPrototypeModel.Tile tile)
    {
        if (turnAnimating || gameState.State != PrototypeGameState.Playing) return;
        if (model.IsBlocked(tile))
        {
            audioManager.Play(PrototypeSound.BlockedTile);
            return;
        }
        int herb = tile.Herb;
        int trayBefore = model.Tray.Count;
        int target = model.Tray.LastIndexOf(herb);
        target = target < 0 ? model.Tray.Count : target + 1;
        RectTransform source = tileButtons[tile].GetComponent<RectTransform>();
        Vector3 start = source.TransformPoint(source.rect.center);
        Vector3 finish = figmaShell != null
            ? figmaShell.GetTraySlotWorldCenter(target)
            : slotImages[target].rectTransform.TransformPoint(
                slotImages[target].rectTransform.rect.center);
        int matchesBefore = model.Collected[herb];
        if (!gameState.TrySelect(tile)) return;
        audioManager.Play(PrototypeSound.TileSelect);
        turnAnimating = true;
        tileButtons[tile].gameObject.SetActive(false);
        tileDepth[tile].gameObject.SetActive(false);
        StartCoroutine(AnimateSelection(herb, start, finish,
            model.Collected[herb] > matchesBefore,
            trayBefore < 6 && model.Tray.Count == 6));
    }

    private void CreateAnimationLayer(RectTransform parent)
    {
        Image shield = Image("Animation Input Shield", parent, Color.clear);
        Stretch(shield.rectTransform);
        animationLayer = shield.rectTransform;
        animationLayer.gameObject.SetActive(false);
    }

    private void CreateEffectsLayer(RectTransform parent)
    {
        RectTransform layer = Rect("Visual Effects", parent);
        Stretch(layer);
        visualEffects.SetLayer(layer);
    }

    private IEnumerator AnimateSelection(int herb, Vector3 start, Vector3 finish,
        bool matched, bool almostFull)
    {
        animationLayer.gameObject.SetActive(true);
        Image flying = RoundedImage("Moving Tile", animationLayer,
            new Color(1f, .94f, .78f));
        flying.raycastTarget = false;
        RectTransform rect = flying.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        Sprite herbSprite = art != null ? art.Get(HerbArtKeys[herb]) : null;
        if (herbSprite != null)
        {
            Image icon = Image("Herb Art", rect, Color.white);
            icon.sprite = herbSprite;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            Place(icon.rectTransform, new Vector2(.10f, .10f), new Vector2(.90f, .90f));
        }
        else
        {
            Text label = Label("Herb", rect, 23, TextAnchor.MiddleCenter, Background);
            Stretch(label.rectTransform);
            label.text = GameplayPrototypeModel.HerbIds[herb].Replace(" ", "\n");
        }
        Vector2 from = animationLayer.InverseTransformPoint(start);
        Vector2 to = animationLayer.InverseTransformPoint(finish);
        float elapsed = 0f;
        const float duration = 0.22f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = 1f - (1f - t) * (1f - t) * (1f - t);
            rect.anchoredPosition = Vector2.LerpUnclamped(from, to, t);
            rect.sizeDelta = Vector2.LerpUnclamped(
                new Vector2(116f, 116f), new Vector2(112f, 112f), t);
            yield return null;
        }
        Destroy(flying.gameObject);
        visualEffects.Burst(finish, HerbColors[herb], matched ? 13 : 5);

        if (almostFull) audioManager.Play(PrototypeSound.TrayAlmostFull);

        if (matched)
        {
            audioManager.Play(PrototypeSound.Match);
            Text match = Label("Match Feedback", animationLayer, 38,
                TextAnchor.MiddleCenter, HerbColors[herb]);
            match.rectTransform.anchorMin = match.rectTransform.anchorMax =
                new Vector2(0.5f, 0.5f);
            match.rectTransform.sizeDelta = new Vector2(340f, 80f);
            match.text = "MATCH  +1 HERB";
            elapsed = 0f;
            const float matchDuration = 0.24f;
            while (elapsed < matchDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / matchDuration);
                match.rectTransform.anchoredPosition = to + Vector2.up * (20f + 75f * t);
                Color color = HerbColors[herb];
                color.a = 1f - t;
                match.color = color;
                yield return null;
            }
            Destroy(match.gameObject);
        }

        bool showResult = gameState.State != PrototypeGameState.Playing;
        if (showResult) endFade.alpha = 0f;
        ApplyTurnResult();
        if (showResult)
        {
            elapsed = 0f;
            const float popupDuration = 0.20f;
            while (elapsed < popupDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                endFade.alpha = Mathf.Clamp01(elapsed / popupDuration);
                yield return null;
            }
            endFade.alpha = 1f;
        }
        animationLayer.gameObject.SetActive(false);
        turnAnimating = false;
    }

    private void ApplyTurnResult()
    {
        if (gameState.State == PrototypeGameState.Complete)
        {
            if (!progress.Complete(model.LevelId, model.Collected))
                Debug.LogError("GameplayPrototype: could not save completed level " + model.LevelId);
            else
                PrototypeProgressStore.Save(progress);
        }
        Refresh();
        if (figmaShell != null && gameState.State != lastAnnouncedState)
        {
            if (gameState.State == PrototypeGameState.Complete)
                figmaShell.ShowResult(true);
            else if (gameState.State == PrototypeGameState.TrayFull ||
                     gameState.State == PrototypeGameState.Failed)
                figmaShell.ShowResult(false);
        }
        if (gameState.State != lastAnnouncedState)
        {
            if (gameState.State == PrototypeGameState.Complete)
            {
                audioManager.Play(PrototypeSound.Complete);
                visualEffects.Burst(endTitle.rectTransform, HerbColors[3], 16);
            }
            else if (gameState.State == PrototypeGameState.Failed)
            {
                audioManager.Play(PrototypeSound.Failed);
                visualEffects.Burst(endTitle.rectTransform, HerbColors[5], 9);
            }
            else if (gameState.State == PrototypeGameState.TrayFull)
            {
                audioManager.Play(PrototypeSound.TrayWarning);
                visualEffects.Burst(endTitle.rectTransform, HerbColors[1], 9);
            }
            lastAnnouncedState = gameState.State;
        }
    }

    private void Retry()
    {
        if (gameState.State != PrototypeGameState.Failed) return;
        gameState.Retry();
        visualEffects.Clear();
        lastAnnouncedState = PrototypeGameState.Playing;
        Refresh();
    }

    private void Continue()
    {
        if (gameState.State != PrototypeGameState.Complete ||
            progress.HighestCompletedLevel != model.LevelId)
            return;
        LoadCurrentLevel();
    }

    private void Refresh()
    {
        if (figmaShell != null) figmaShell.RefreshTray(model.Tray);
        int remaining = model.RemainingTileCount;
        foreach (GameplayPrototypeModel.Tile tile in model.Tiles)
        {
            Button button = tileButtons[tile];
            button.gameObject.SetActive(!tile.Taken);
            tileDepth[tile].gameObject.SetActive(!tile.Taken);
            if (tile.Taken) continue;
            bool blocked = model.IsBlocked(tile);
            button.interactable = gameState.State == PrototypeGameState.Playing &&
                model.Tray.Count < GameplayPrototypeModel.TrayCapacity;
            button.image.color = blocked ? new Color(.77f, .74f, .66f) :
                new Color(1f, .94f, .78f);
            if (tileArt.TryGetValue(tile, out Image herbImage))
            {
                herbImage.sprite = art.Get(HerbArtKeys[tile.Herb]);
                herbImage.color = blocked ? new Color(.58f, .58f, .58f, 1f) : Color.white;
            }
            else
                button.GetComponentInChildren<Text>().text =
                    GameplayPrototypeModel.HerbIds[tile.Herb].Replace(" ", "\n") + "\nL" + tile.Layer;
        }
        boardCount.text = "BOARD  " + remaining + " / " + model.Tiles.Count;
        trayTitle.text = "TRAY  ·  7 SLOTS  |  RESERVE " + model.ReservedTiles.Count + "/3";
        for (int i = 0; i < slotImages.Length; i++)
        {
            bool filled = i < model.Tray.Count;
            int herb = filled ? model.Tray[i] : -1;
            slotImages[i].color = filled ? new Color(1f, .94f, .78f) : Color.clear;
            Sprite herbSprite = filled && art != null ? art.Get(HerbArtKeys[herb]) : null;
            slotArt[i].sprite = herbSprite;
            slotArt[i].gameObject.SetActive(herbSprite != null);
            slotLabels[i].text = filled && herbSprite == null
                ? GameplayPrototypeModel.HerbIds[herb].Replace(" ", "\n") :
                filled ? string.Empty : "·";
        }
        for (int i = 0; i < gameplayBoosterButtons.Length; i++)
        {
            if (gameplayBoosterButtons[i] == null) continue;
            gameplayBoosterCounts[i].text = progress.BoosterQuantity(i).ToString();
        }
        for (int i = 0; i < collectedLabels.Length; i++)
        {
            collectedLabels[i].gameObject.SetActive(false);
            collectedLabels[i].text = GameplayPrototypeModel.HerbIds[i] + "  " + model.Collected[i];
        }

        bool complete = gameState.State == PrototypeGameState.Complete;
        bool failed = gameState.State == PrototypeGameState.Failed;
        bool trayFull = gameState.State == PrototypeGameState.TrayFull;
        levelSelectButton.interactable = !complete && !failed && !trayFull;
        if (complete || failed || trayFull) levelSelectOverlay.SetActive(false);
        endOverlay.SetActive(false);
        failedRetry.SetActive(failed);
        completeWorkshop.SetActive(false);
        completeContinue.SetActive(complete);
        trayFullActions.SetActive(trayFull);
        trayFullUndo.interactable = progress.CanUseBooster(PrototypeBoosterCatalog.Undo) && model.CanUndo;
        trayFullReserve.interactable = progress.CanUseBooster(PrototypeBoosterCatalog.Reserve) && model.CanReserve;
        trayFullShop.interactable =
            (model.CanUndo && progress.CanBuyBooster(PrototypeBoosterCatalog.Undo)) ||
            (model.CanReserve && progress.CanBuyBooster(PrototypeBoosterCatalog.Reserve));
        if (complete || failed || trayFull)
        {
            endTitle.text = complete ? "LEVEL COMPLETE" :
                trayFull ? "TRAY FULL" : "LEVEL FAILED";
            endDetails.text = complete
                ? (progress.IsFinished ? "All 10 levels completed!" :
                    "All herbs gathered! Level " + progress.CurrentLevel + " unlocked.")
                : trayFull ? "Use a Booster to free space, or give up." :
                    "The tray is full. Try again!";
        }
    }

    private void ApplySafeArea(RectTransform rect)
    {
        Rect safe = Screen.safeArea;
        rect.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
        rect.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private static Image Image(string name, Transform parent, Color color)
    {
        RectTransform rect = Rect(name, parent);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        return image;
    }

    private Button Button(string name, Transform parent, Color color)
    {
        Image image = Image(name, parent, color);
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        return button;
    }

    private Text Label(string name, Transform parent, int size, TextAnchor alignment, Color color)
    {
        RectTransform rect = Rect(name, parent);
        var label = rect.gameObject.AddComponent<Text>();
        label.font = font;
        label.fontSize = size;
        label.alignment = alignment;
        label.color = color;
        label.raycastTarget = false;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 15;
        label.resizeTextMaxSize = size;
        return label;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static void Place(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}

