using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuController : MonoBehaviour
{
    private static readonly Color Ink = new Color(0.08f, 0.16f, 0.17f, 0.96f);
    private static readonly Color Paper = new Color(0.96f, 0.89f, 0.72f, 1f);
    private static readonly Color FireflyGold = new Color(1f, 0.79f, 0.38f, 1f);

    private TMP_FontAsset font;
    private Sprite solidSprite;
    private GameObject optionsOverlay;
    private GameObject creditsOverlay;
    private Button playButton;
    private Button creditsBackButton;
    private Slider volumeSlider;

    private void Awake()
    {
        font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (font == null)
        {
            throw new MissingReferenceException("The menu font could not be loaded from Resources.");
        }

        EnsureEventSystem();
        solidSprite = CreateSolidSprite();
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

        Sprite[] backgroundSprites = Resources.LoadAll<Sprite>("LanternTreeL");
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
        BuildOptionsPanel(canvasObject.transform);
        BuildCreditsPanel(canvasObject.transform);
        EventSystem.current.SetSelectedGameObject(playButton.gameObject);
    }

    private void BuildMainMenu(Transform parent)
    {
        GameObject mainMenu = CreateRect("Main Menu", parent, Vector2.zero, Vector2.zero);
        StretchToParent(mainMenu.GetComponent<RectTransform>());

        TextMeshProUGUI title = CreateText(mainMenu.transform, "GLIMMER", new Vector2(0f, 320f), new Vector2(1000f, 145f), 125f, Paper);
        title.fontStyle = FontStyles.Bold;
        title.characterSpacing = 9f;
        title.outlineWidth = 0.1f;
        title.outlineColor = Ink;

        TextMeshProUGUI subtitle = CreateText(mainMenu.transform, "FOLLOW THE GLOW", new Vector2(0f, 222f), new Vector2(800f, 46f), 30f, FireflyGold);
        subtitle.characterSpacing = 7f;

        Image titleRule = CreateImage("Title Rule", mainMenu.transform, new Vector2(0f, 187f), new Vector2(150f, 2f), new Color(1f, 0.79f, 0.38f, 0.68f));
        titleRule.raycastTarget = false;

        playButton = CreateButton(mainMenu.transform, "Play Button", "PLAY", new Vector2(0f, 70f), Play);
        CreateButton(mainMenu.transform, "Options Button", "OPTIONS", new Vector2(0f, -15f), ShowOptions);
        CreateButton(mainMenu.transform, "Credits Button", "CREDITS", new Vector2(0f, -100f), ShowCredits);
        CreateButton(mainMenu.transform, "Quit Button", "QUIT", new Vector2(0f, -185f), Quit);

        TextMeshProUGUI footer = CreateText(mainMenu.transform, "A SMALL LIGHT IN THE WOODS", new Vector2(0f, -470f), new Vector2(800f, 34f), 25f, new Color(0.93f, 0.88f, 0.73f, 0.76f));
        footer.characterSpacing = 4f;
    }

    private void BuildOptionsPanel(Transform parent)
    {
        optionsOverlay = CreateModalBackground(parent, "Options Overlay");
        GameObject panel = CreateModalCard(optionsOverlay.transform, "Options Card", new Vector2(680f, 490f));

        CreateText(panel.transform, "OPTIONS", new Vector2(0f, 155f), new Vector2(560f, 70f), 48f, Paper).fontStyle = FontStyles.Bold;
        CreateText(panel.transform, "MASTER VOLUME", new Vector2(0f, 45f), new Vector2(440f, 44f), 22f, FireflyGold).characterSpacing = 2f;

        GameObject sliderObject = CreateRect("Volume Slider", panel.transform, new Vector2(0f, -25f), new Vector2(420f, 30f));
        Image trackImage = sliderObject.AddComponent<Image>();
        trackImage.sprite = solidSprite;
        trackImage.color = new Color(0.35f, 0.46f, 0.40f, 1f);
        volumeSlider = sliderObject.AddComponent<Slider>();
        volumeSlider.minValue = 0f;
        volumeSlider.maxValue = 1f;
        volumeSlider.direction = Slider.Direction.LeftToRight;

        GameObject fillArea = CreateRect("Fill Area", sliderObject.transform, Vector2.zero, Vector2.zero);
        RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
        fillAreaRect.anchorMin = Vector2.zero;
        fillAreaRect.anchorMax = Vector2.one;
        fillAreaRect.offsetMin = new Vector2(8f, 5f);
        fillAreaRect.offsetMax = new Vector2(-8f, -5f);

        GameObject fill = CreateRect("Fill", fillArea.transform, Vector2.zero, Vector2.zero);
        RectTransform fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        Image fillImage = fill.AddComponent<Image>();
        fillImage.sprite = solidSprite;
        fillImage.color = FireflyGold;

        GameObject handle = CreateRect("Handle", sliderObject.transform, Vector2.zero, new Vector2(26f, 34f));
        Image handleImage = handle.AddComponent<Image>();
        handleImage.sprite = solidSprite;
        handleImage.color = Paper;
        RectTransform handleRect = handle.GetComponent<RectTransform>();
        handleRect.anchorMin = new Vector2(0f, 0.5f);
        handleRect.anchorMax = new Vector2(0f, 0.5f);
        handleRect.pivot = new Vector2(0.5f, 0.5f);

        volumeSlider.fillRect = fillRect;
        volumeSlider.handleRect = handleRect;
        volumeSlider.targetGraphic = handleImage;
        volumeSlider.value = AudioListener.volume;
        volumeSlider.onValueChanged.AddListener(value => AudioListener.volume = value);

        CreateButton(panel.transform, "Options Back Button", "BACK", new Vector2(0f, -145f), HideOptions);
        optionsOverlay.SetActive(false);
    }

    private void BuildCreditsPanel(Transform parent)
    {
        creditsOverlay = CreateModalBackground(parent, "Credits Overlay");
        GameObject panel = CreateModalCard(creditsOverlay.transform, "Credits Card", new Vector2(760f, 510f));

        CreateText(panel.transform, "CREDITS", new Vector2(0f, 170f), new Vector2(620f, 72f), 48f, Paper).fontStyle = FontStyles.Bold;
        CreateText(panel.transform, "A little adventure through a moonlit woodland.", new Vector2(0f, 80f), new Vector2(620f, 48f), 23f, FireflyGold);
        CreateText(panel.transform, "Made with care, curiosity, and a few fireflies.", new Vector2(0f, 28f), new Vector2(620f, 44f), 20f, Paper);
        CreateText(panel.transform, "Thank you for playing.", new Vector2(0f, -38f), new Vector2(620f, 42f), 20f, Paper);
        creditsBackButton = CreateButton(panel.transform, "Credits Back Button", "BACK", new Vector2(0f, -170f), HideCredits);

        creditsOverlay.SetActive(false);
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

    private void ShowOptions()
    {
        optionsOverlay.SetActive(true);
        EventSystem.current.SetSelectedGameObject(volumeSlider.gameObject);
    }

    private void HideOptions()
    {
        optionsOverlay.SetActive(false);
        EventSystem.current.SetSelectedGameObject(playButton.gameObject);
    }

    private void ShowCredits()
    {
        creditsOverlay.SetActive(true);
        EventSystem.current.SetSelectedGameObject(creditsBackButton.gameObject);
    }

    private void HideCredits()
    {
        creditsOverlay.SetActive(false);
        EventSystem.current.SetSelectedGameObject(playButton.gameObject);
    }

    private void Play()
    {
        SceneManager.LoadScene("LevelSelect");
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
