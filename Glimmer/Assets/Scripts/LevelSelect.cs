using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LevelSelect : MonoBehaviour
{
    private static readonly Color Ink = new Color(0.08f, 0.16f, 0.17f, 0.96f);
    private static readonly Color Paper = new Color(0.96f, 0.89f, 0.72f, 1f);
    private static readonly Color FireflyGold = new Color(1f, 0.79f, 0.38f, 1f);
    private static readonly Color MedalUnfound = new Color(0.35f, 0.46f, 0.40f, 1f);

    private TMP_FontAsset font;
    private Sprite solidSprite;
    private Sprite circleSprite;
    private GameObject level1Overlay;
    private GameObject level2Overlay;
    private GameObject level3Overlay;
    private Button play1Button;
    private Button play2Button;
    private Button play3Button;
    private Button level1PlayButton;
    private Button level2PlayButton;
    private Button level3PlayButton;
    private GameObject shopOverlay;
    private Button shopButton;
    private TextMeshProUGUI pollenText;

    private void Awake()
    {
        font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (font == null)
        {
            throw new MissingReferenceException("The menu font could not be loaded from Resources.");
        }

        EnsureEventSystem();
        solidSprite = CreateSolidSprite();
        circleSprite = CreateCircleSprite();
        BuildCanvas();
    }

    private void EnsureEventSystem()
    {
        if (EventSystem.current != null)
        {
            return;
        }

        GameObject eventSystemObject = new GameObject("EventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<InputSystemUIInputModule>();
    }

    private void BuildCanvas()
    {
        GameObject canvasObject = new GameObject(
            "LanternTree",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1820f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Sprite[] backgroundSprites = Resources.LoadAll<Sprite>("LanternTree");
        if (backgroundSprites.Length == 0)
        {
            throw new MissingReferenceException("The watercolor menu background could not be loaded from Resources.");
        }

        GameObject backgroundObject = CreateRect("Watercolor Tree Background", canvasObject.transform, Vector2.zero, Vector2.zero);
        StretchToParent(backgroundObject.GetComponent<RectTransform>());
        Image backgroundImage = backgroundObject.AddComponent<Image>();
        backgroundImage.sprite = backgroundSprites[0];
        backgroundImage.preserveAspect = false;
        backgroundImage.raycastTarget = false;

        Image wash = CreateImage(
            "Night Wash",
            canvasObject.transform,
            Vector2.zero,
            Vector2.zero,
            new Color(0.02f, 0.07f, 0.09f, 0.17f));
        StretchToParent(wash.rectTransform);
        wash.raycastTarget = false;

        BuildMainMenu(canvasObject.transform);
        BuildLevel1Panel(canvasObject.transform);
        BuildLevel2Panel(canvasObject.transform);
        BuildLevel3Panel(canvasObject.transform);
        shopOverlay = UpgradeShopMenu.Create(canvasObject.transform, HideShop);
        SaveSystem.Saved += RefreshPollen;
        EventSystem.current.SetSelectedGameObject(play1Button.gameObject);
    }

    private void BuildMainMenu(Transform parent)
    {
        GameObject mainMenu = CreateRect("Main Menu", parent, Vector2.zero, Vector2.zero);
        StretchToParent(mainMenu.GetComponent<RectTransform>());

        TextMeshProUGUI title = CreateText(mainMenu.transform, "Level Select", new Vector2(0f, 320f), new Vector2(1000f, 145f), 125f, Paper);
        title.fontStyle = FontStyles.Bold;
        title.characterSpacing = 9f;
        title.outlineWidth = 0.1f;
        title.outlineColor = Ink;


        Image titleRule = CreateImage("Title Rule", mainMenu.transform, new Vector2(0f, 187f), new Vector2(150f, 2f), new Color(1f, 0.79f, 0.38f, 0.68f));
        titleRule.raycastTarget = false;

        // Difficulty applies to whichever level you play next.
        CreateText(mainMenu.transform, "DIFFICULTY", new Vector2(0f, 160f), new Vector2(400f, 34f), 22f, FireflyGold).characterSpacing = 2f;
        OptionsMenu.CreateDifficultyRow(mainMenu.transform, new Vector2(0f, 118f), new Vector2(0f, 12f));

        play1Button = CreateButton(mainMenu.transform, "Play 1 Button", "LEVEL 1", new Vector2(0f, 20f), ShowLevel1);
        play2Button = CreateButton(mainMenu.transform, "Play 2 Button", "LEVEL 2", new Vector2(0f, -65f), ShowLevel2);
        play3Button = CreateButton(mainMenu.transform, "Play 3 Button", "LEVEL 3", new Vector2(0f, -150f), ShowLevel3);
        shopButton = CreateButton(mainMenu.transform, "Shop Button", "UPGRADE SHOP", new Vector2(0f, -235f), ShowShop);
        CreateButton(mainMenu.transform, "Main Menu Button", "MAIN MENU", new Vector2(0f, -320f), () => SceneManager.LoadScene("MainMenu"));
        pollenText = CreateText(mainMenu.transform, "", new Vector2(0f, -392f), new Vector2(600f, 34f), 22f, FireflyGold);
        pollenText.characterSpacing = 3f;
        RefreshPollen();

        TextMeshProUGUI footer = CreateText(mainMenu.transform, "A SMALL LIGHT IN THE WOODS", new Vector2(0f, -470f), new Vector2(800f, 34f), 25f, new Color(0.93f, 0.88f, 0.73f, 0.76f));
        footer.characterSpacing = 4f;
    }

    private void BuildLevel1Panel(Transform parent)
    {
        level1Overlay = CreateModalBackground(parent, "Level 1 Overlay");
        GameObject panel = CreateLevelPanel(level1Overlay.transform, 1, "Level1", "Level 1 Card");
        level1PlayButton = CreateButton(panel.transform, "Play Level 1 Button", "PLAY", new Vector2(0f, -105f), () => LoadLevel("Level1"));
        CreateButton(panel.transform, "Level 1 Back Button", "BACK", new Vector2(0f, -185f), HideLevel1);
        level1Overlay.SetActive(false);
    }

    private void BuildLevel2Panel(Transform parent)
    {
        level2Overlay = CreateModalBackground(parent, "Level 2 Overlay");
        GameObject panel = CreateLevelPanel(level2Overlay.transform, 2, "Level2", "Level 2 Card");
        level2PlayButton = CreateButton(panel.transform, "Play Level 2 Button", "PLAY", new Vector2(0f, -105f), () => LoadLevel("Level2"));
        CreateButton(panel.transform, "Level 2 Back Button", "BACK", new Vector2(0f, -185f), HideLevel2);
        level2Overlay.SetActive(false);
    }

    private void BuildLevel3Panel(Transform parent)
    {
        level3Overlay = CreateModalBackground(parent, "Level 3 Overlay");
        GameObject panel = CreateLevelPanel(level3Overlay.transform, 3, "Level3", "Level 3 Card");
        level3PlayButton = CreateButton(panel.transform, "Play Level 3 Button", "PLAY", new Vector2(0f, -105f), () => LoadLevel("Level3"));
        CreateButton(panel.transform, "Level 3 Back Button", "BACK", new Vector2(0f, -185f), HideLevel3);
        level3Overlay.SetActive(false);
    }

    private GameObject CreateLevelPanel(Transform parent, int levelNumber, string sceneName, string cardName)
    {
        GameObject panel = CreateModalCard(parent, cardName, new Vector2(720f, 530f));
        CreateText(panel.transform, "LEVEL " + levelNumber, new Vector2(0f, 188f), new Vector2(560f, 64f), 48f, Paper).fontStyle = FontStyles.Bold;
        TextMeshProUGUI progressText = CreateText(
            panel.transform,
            string.Empty,
            new Vector2(0f, 105f),
            new Vector2(560f, 42f),
            22f,
            FireflyGold);
        progressText.characterSpacing = 2f;
        // (Created after the progress text, which UpdateVisiblePanelMedals finds as child 1.)
        TextMeshProUGUI subtitle = CreateText(panel.transform, LevelSubtitle(levelNumber), new Vector2(0f, 146f), new Vector2(620f, 30f), 19f,
            new Color(0.93f, 0.88f, 0.73f, 0.7f));
        subtitle.characterSpacing = 3f;

        Image[] medals = new Image[FireflyProgress.MaxFirefliesPerLevel];
        for (int i = 0; i < medals.Length; i++)
        {
            GameObject medal = CreateRect(
                "Firefly Medal " + (i + 1),
                panel.transform,
                new Vector2((i - 1) * 100f, 15f),
                new Vector2(64f, 64f));
            medals[i] = medal.AddComponent<Image>();
            medals[i].sprite = circleSprite;
            CreateText(medal.transform, (i + 1).ToString(), Vector2.zero, new Vector2(64f, 64f), 27f, Ink).fontStyle = FontStyles.Bold;
        }

        TextMeshProUGUI bestText = CreateText(panel.transform, string.Empty, new Vector2(0f, -45f), new Vector2(620f, 34f), 20f, Paper);
        bestText.gameObject.name = "Best Text";
        bestText.characterSpacing = 2f;

        UpdateMedals(sceneName, progressText, medals);
        return panel;
    }

    /// <summary>Each level's name and what's new in it.</summary>
    private static string LevelSubtitle(int levelNumber)
    {
        switch (levelNumber)
        {
            case 1: return "MOONLIT MEADOW  ·  LEARN TO GLOW";
            case 2: return "MISTY HOLLOW  ·  MIND THE THORNS";
            case 3: return "LANTERN HEIGHTS  ·  RIDE THE WIND";
            default: return "";
        }
    }

    private void UpdateMedals(string sceneName, TextMeshProUGUI progressText, Image[] medals)
    {
        int firefliesFound = FireflyProgress.GetFirefliesFound(sceneName);
        progressText.text = "FIREFLIES FOUND: " + firefliesFound + " / " + FireflyProgress.MaxFirefliesPerLevel;
        Transform best = progressText.transform.parent.Find("Best Text");
        if (best != null)
        {
            LevelRecord record = SaveSystem.GetLevel(sceneName);
            int murals = MuralLibrary.CountFound(sceneName);
            int muralTotal = MuralLibrary.CountInLevel(sceneName);
            string stars = record != null && record.completed ? "BEST " + record.bestStars + " / 3 STARS" : "NOT COMPLETED YET";
            string muralText = muralTotal > 0 ? "   ·   MURALS " + murals + " / " + muralTotal : "";
            best.GetComponent<TextMeshProUGUI>().text = stars + muralText;
        }
        for (int i = 0; i < medals.Length; i++)
        {
            medals[i].color = firefliesFound > i ? FireflyGold : MedalUnfound;
        }
    }

    private GameObject CreateModalBackground(Transform parent, string name)
    {
        GameObject overlay = CreateRect(name, parent, Vector2.zero, Vector2.zero);
        StretchToParent(overlay.GetComponent<RectTransform>());
        Image image = overlay.AddComponent<Image>();
        image.sprite = solidSprite;
        image.color = new Color(0.015f, 0.04f, 0.05f, 0.78f);
        return overlay;
    }

    private GameObject CreateModalCard(Transform parent, string name, Vector2 size)
    {
        GameObject card = CreateRect(name, parent, Vector2.zero, size);
        Image image = card.AddComponent<Image>();
        image.sprite = solidSprite;
        image.color = Ink;
        return card;
    }

    private Button CreateButton(Transform parent, string name, string label, Vector2 position, UnityEngine.Events.UnityAction onClick)
    {
        GameObject buttonObject = CreateRect(name, parent, position, new Vector2(420f, 66f));
        Image image = buttonObject.AddComponent<Image>();
        image.sprite = solidSprite;
        image.color = new Color(0.92f, 0.86f, 0.70f, 0.92f);

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        button.colors = new ColorBlock
        {
            normalColor = new Color(0.92f, 0.86f, 0.70f, 0.92f),
            highlightedColor = new Color(1f, 0.83f, 0.48f, 1f),
            pressedColor = new Color(0.77f, 0.64f, 0.43f, 1f),
            selectedColor = new Color(1f, 0.83f, 0.48f, 1f),
            disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.5f),
            colorMultiplier = 1f,
            fadeDuration = 0.12f
        };
        button.onClick.AddListener(GameAudio.Click);
        button.onClick.AddListener(onClick);

        TextMeshProUGUI text = CreateText(buttonObject.transform, label, Vector2.zero, new Vector2(400f, 60f), 25f, Ink);
        text.fontStyle = FontStyles.Bold;
        text.characterSpacing = 4f;
        return button;
    }

    private TextMeshProUGUI CreateText(Transform parent, string value, Vector2 position, Vector2 size, float fontSize, Color color)
    {
        GameObject textObject = CreateRect(value, parent, position, size);
        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = value;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.enableWordWrapping = true;
        text.raycastTarget = false;
        return text;
    }

    private Image CreateImage(string name, Transform parent, Vector2 position, Vector2 size, Color color)
    {
        GameObject imageObject = CreateRect(name, parent, position, size);
        Image image = imageObject.AddComponent<Image>();
        image.sprite = solidSprite;
        image.color = color;
        return image;
    }

    private static GameObject CreateRect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform));
        gameObject.transform.SetParent(parent, false);
        RectTransform rect = gameObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return gameObject;
    }

    private static void StretchToParent(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static Sprite CreateSolidSprite()
    {
        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f));
    }

    private static Sprite CreateCircleSprite()
    {
        const int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        float radius = size * 0.48f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, distance <= radius ? 1f : 0f));
            }
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
    }

    private void ShowLevel1()
    {
        level1Overlay.SetActive(true);
        UpdateLevel1Medals();
        EventSystem.current.SetSelectedGameObject(level1PlayButton.gameObject);
    }

    private void ShowLevel2()
    {
        level2Overlay.SetActive(true);
        UpdateLevel2Medals();
        EventSystem.current.SetSelectedGameObject(level2PlayButton.gameObject);
    }

    private void ShowLevel3()
    {
        level3Overlay.SetActive(true);
        UpdateLevel3Medals();
        EventSystem.current.SetSelectedGameObject(level3PlayButton.gameObject);
    }

    private void UpdateLevel1Medals()
    {
        UpdateVisiblePanelMedals(level1Overlay, "Level1");
    }

    private void UpdateLevel2Medals()
    {
        UpdateVisiblePanelMedals(level2Overlay, "Level2");
    }

    private void UpdateLevel3Medals()
    {
        UpdateVisiblePanelMedals(level3Overlay, "Level3");
    }

    private void UpdateVisiblePanelMedals(GameObject overlay, string sceneName)
    {
        Transform card = overlay.transform.GetChild(0);
        TextMeshProUGUI progressText = card.GetChild(1).GetComponent<TextMeshProUGUI>();
        Image[] medals = new Image[FireflyProgress.MaxFirefliesPerLevel];
        for (int i = 0; i < medals.Length; i++)
        {
            medals[i] = card.Find("Firefly Medal " + (i + 1)).GetComponent<Image>();
        }
        UpdateMedals(sceneName, progressText, medals);
    }

    private void HideLevel1()
    {
        level1Overlay.SetActive(false);
        EventSystem.current.SetSelectedGameObject(play1Button.gameObject);
    }

    private void HideLevel2()
    {
        level2Overlay.SetActive(false);
        EventSystem.current.SetSelectedGameObject(play2Button.gameObject);
    }

    private void HideLevel3()
    {
        level3Overlay.SetActive(false);
        EventSystem.current.SetSelectedGameObject(play3Button.gameObject);
    }

    private void ShowShop()
    {
        shopOverlay.SetActive(true);
    }

    private void HideShop()
    {
        shopOverlay.SetActive(false);
        EventSystem.current.SetSelectedGameObject(shopButton.gameObject);
    }

    private void RefreshPollen()
    {
        if (pollenText != null) pollenText.text = "POLLEN: " + SaveSystem.Data.pollen;
    }

    private void OnDestroy()
    {
        SaveSystem.Saved -= RefreshPollen;
    }

    private void LoadLevel(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

    private void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
