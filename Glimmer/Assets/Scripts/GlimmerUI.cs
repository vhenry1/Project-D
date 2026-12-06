using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Shared helpers for building Glimmer's in-level UI (HUD, pause, game over, level complete)
// in code, using the same colors and button style as the main menu and level select.
public static class GlimmerUI
{
    public static readonly Color Ink = new Color(0.08f, 0.16f, 0.17f, 0.96f);
    public static readonly Color Paper = new Color(0.96f, 0.89f, 0.72f, 1f);
    public static readonly Color FireflyGold = new Color(1f, 0.79f, 0.38f, 1f);
    public static readonly Color MedalUnfound = new Color(0.35f, 0.46f, 0.40f, 1f);
    public static readonly Color Overlay = new Color(0.015f, 0.04f, 0.05f, 0.78f);

    private static TMP_FontAsset font;
    private static Sprite solidSprite;
    private static Sprite circleSprite;

    public static TMP_FontAsset Font
    {
        get
        {
            if (font == null)
            {
                font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
                if (font == null)
                {
                    throw new MissingReferenceException("The menu font could not be loaded from Resources.");
                }
            }
            return font;
        }
    }

    public static Sprite Solid => solidSprite != null ? solidSprite : (solidSprite = MakeSolidSprite());
    public static Sprite Circle => circleSprite != null ? circleSprite : (circleSprite = MakeCircleSprite());

    public static void EnsureEventSystem()
    {
        if (EventSystem.current != null || Object.FindAnyObjectByType<EventSystem>() != null)
        {
            return;
        }
        GameObject eventSystemObject = new GameObject("EventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<InputSystemUIInputModule>();
    }

    public static Canvas CreateCanvas(string name, int sortOrder)
    {
        GameObject canvasObject = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortOrder;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1820f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    public static GameObject CreateRect(string name, Transform parent, Vector2 position, Vector2 size)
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

    /// <summary>Anchors a rect to a screen corner/edge (e.g. new Vector2(0,1) = top left).</summary>
    public static void Anchor(RectTransform rect, Vector2 anchor)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
    }

    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    public static Image CreateImage(string name, Transform parent, Vector2 position, Vector2 size, Color color, Sprite sprite = null)
    {
        Image image = CreateRect(name, parent, position, size).AddComponent<Image>();
        image.sprite = sprite != null ? sprite : Solid;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    public static TextMeshProUGUI CreateText(Transform parent, string value, Vector2 position, Vector2 size, float fontSize, Color color)
    {
        TextMeshProUGUI text = CreateRect(value, parent, position, size).AddComponent<TextMeshProUGUI>();
        text.font = Font;
        text.text = value;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    /// <summary>Full-screen dark overlay with a centered card. Returns the card.</summary>
    public static GameObject CreateModal(Transform parent, string name, Vector2 cardSize, out GameObject overlay)
    {
        overlay = CreateRect(name + " Overlay", parent, Vector2.zero, Vector2.zero);
        Stretch(overlay.GetComponent<RectTransform>());
        Image dim = overlay.AddComponent<Image>();
        dim.sprite = Solid;
        dim.color = Overlay;

        GameObject card = CreateRect(name + " Card", overlay.transform, Vector2.zero, cardSize);
        Image cardImage = card.AddComponent<Image>();
        cardImage.sprite = Solid;
        cardImage.color = Ink;
        return card;
    }

    public static Button CreateButton(Transform parent, string label, Vector2 position, UnityEngine.Events.UnityAction onClick)
    {
        return CreateButton(parent, label, position, new Vector2(420f, 66f), onClick);
    }

    public static Button CreateButton(Transform parent, string label, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        GameObject buttonObject = CreateRect(label + " Button", parent, position, size);
        Image image = buttonObject.AddComponent<Image>();
        image.sprite = Solid;
        image.color = new Color(0.92f, 0.86f, 0.70f, 0.92f);

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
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

        TextMeshProUGUI text = CreateText(buttonObject.transform, label, Vector2.zero, size - new Vector2(20f, 6f), size.y < 60f ? 21f : 25f, Ink);
        text.fontStyle = FontStyles.Bold;
        text.characterSpacing = size.y < 60f ? 2f : 4f;
        return button;
    }

    /// <summary>Shows a button as the chosen one in a row of choices (gold instead of paper).</summary>
    public static void SetChosen(Button button, bool chosen)
    {
        ColorBlock colors = button.colors;
        colors.normalColor = chosen ? FireflyGold : new Color(0.92f, 0.86f, 0.70f, 0.92f);
        button.colors = colors;
    }

    /// <summary>Sets a button's label text.</summary>
    public static void SetLabel(Button button, string label)
    {
        TextMeshProUGUI text = button.GetComponentInChildren<TextMeshProUGUI>();
        if (text != null) text.text = label;
    }

    public static Slider CreateVolumeSlider(Transform parent, Vector2 position)
    {
        GameObject sliderObject = CreateRect("Volume Slider", parent, position, new Vector2(420f, 30f));
        Image track = sliderObject.AddComponent<Image>();
        track.sprite = Solid;
        track.color = MedalUnfound;
        Slider slider = sliderObject.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;

        GameObject fillArea = CreateRect("Fill Area", sliderObject.transform, Vector2.zero, Vector2.zero);
        RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
        Stretch(fillAreaRect);
        fillAreaRect.offsetMin = new Vector2(8f, 5f);
        fillAreaRect.offsetMax = new Vector2(-8f, -5f);

        Image fill = CreateImage("Fill", fillArea.transform, Vector2.zero, Vector2.zero, FireflyGold);
        Stretch(fill.rectTransform);

        Image handle = CreateImage("Handle", sliderObject.transform, Vector2.zero, new Vector2(26f, 34f), Paper);
        handle.raycastTarget = true;
        Anchor(handle.rectTransform, new Vector2(0f, 0.5f));
        handle.rectTransform.pivot = new Vector2(0.5f, 0.5f);

        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.value = AudioListener.volume;
        slider.onValueChanged.AddListener(SaveSystem.SetVolume);
        return slider;
    }

    private static Sprite MakeSolidSprite()
    {
        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f));
    }

    private static Sprite MakeCircleSprite()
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
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(radius - distance + 0.5f)));
            }
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
    }
}
