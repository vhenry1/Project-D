using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

// Options panel: volume, difficulty, glow color, and fullscreen. Everything is saved
// to the save file right away. Built in code like the other menus.
public class OptionsMenu : MonoBehaviour
{
    private Slider volumeSlider;
    private Action refreshDifficulty;
    private Button[] colorButtons;
    private Button fullscreenButton;

    /// <summary>Builds the options overlay under parent (hidden). Returns the overlay.</summary>
    public static GameObject Create(Transform parent, UnityAction onBack)
    {
        GameObject card = GlimmerUI.CreateModal(parent, "Options", new Vector2(820f, 780f), out GameObject overlay);
        OptionsMenu menu = overlay.AddComponent<OptionsMenu>();
        menu.Build(card.transform, onBack);
        overlay.SetActive(false);
        return overlay;
    }

    private void Build(Transform card, UnityAction onBack)
    {
        GlimmerUI.CreateText(card, "OPTIONS", new Vector2(0f, 320f), new Vector2(600f, 70f), 48f, GlimmerUI.Paper).fontStyle = FontStyles.Bold;

        Label(card, "MASTER VOLUME", 235f);
        volumeSlider = GlimmerUI.CreateVolumeSlider(card, new Vector2(0f, 190f));

        Label(card, "DIFFICULTY", 120f);
        refreshDifficulty = CreateDifficultyRow(card, new Vector2(0f, 70f), new Vector2(0f, 22f));

        Label(card, "GLOW COLOR", -45f);
        colorButtons = new Button[GameSettings.GlowColors.Length];
        for (int i = 0; i < colorButtons.Length; i++)
        {
            int index = i;
            float x = (i - (colorButtons.Length - 1) * 0.5f) * 175f;
            colorButtons[i] = GlimmerUI.CreateButton(card, GameSettings.GlowColorNames[i], new Vector2(x, -95f), new Vector2(160f, 50f), () =>
            {
                GameSettings.GlowColorIndex = index;
                Refresh();
            });
            // A colored dot on each swatch button.
            GlimmerUI.CreateImage("Swatch", colorButtons[i].transform, new Vector2(0f, 38f), new Vector2(22f, 22f),
                GameSettings.GlowColors[i], GlimmerUI.Circle);
        }

        fullscreenButton = GlimmerUI.CreateButton(card, "FULLSCREEN: ON", new Vector2(0f, -190f), new Vector2(320f, 56f), () =>
        {
            SaveSystem.SetFullscreen(!SaveSystem.Data.fullscreen);
            Refresh();
        });

        GlimmerUI.CreateButton(card, "BACK", new Vector2(0f, -300f), onBack);
    }

    private static void Label(Transform card, string text, float y)
    {
        GlimmerUI.CreateText(card, text, new Vector2(0f, y), new Vector2(500f, 40f), 22f, GlimmerUI.FireflyGold).characterSpacing = 2f;
    }

    private void OnEnable()
    {
        Refresh();
        if (EventSystem.current != null && volumeSlider != null)
        {
            EventSystem.current.SetSelectedGameObject(volumeSlider.gameObject);
        }
    }

    private void Refresh()
    {
        if (volumeSlider == null) return;
        volumeSlider.SetValueWithoutNotify(SaveSystem.Data.volume);
        refreshDifficulty?.Invoke();
        for (int i = 0; i < colorButtons.Length; i++)
        {
            GlimmerUI.SetChosen(colorButtons[i], i == GameSettings.GlowColorIndex);
        }
        GlimmerUI.SetLabel(fullscreenButton, SaveSystem.Data.fullscreen ? "FULLSCREEN: ON" : "FULLSCREEN: OFF");
    }

    /// <summary>
    /// A row of Easy / Normal / Hard buttons with a description underneath.
    /// Used by the options menu and level select. Returns a function that refreshes it.
    /// </summary>
    public static Action CreateDifficultyRow(Transform parent, Vector2 center, Vector2 descriptionOffset)
    {
        Difficulty[] values = (Difficulty[])Enum.GetValues(typeof(Difficulty));
        Button[] buttons = new Button[values.Length];
        TextMeshProUGUI description = GlimmerUI.CreateText(parent, "", center - new Vector2(0f, 48f) + descriptionOffset,
            new Vector2(640f, 32f), 18f, new Color(0.93f, 0.88f, 0.73f, 0.8f));

        Action refresh = () =>
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                GlimmerUI.SetChosen(buttons[i], values[i] == GameSettings.Difficulty);
            }
            description.text = GameSettings.Describe(GameSettings.Difficulty);
        };

        for (int i = 0; i < values.Length; i++)
        {
            Difficulty value = values[i];
            float x = (i - (values.Length - 1) * 0.5f) * 190f;
            buttons[i] = GlimmerUI.CreateButton(parent, value.ToString().ToUpperInvariant(), center + new Vector2(x, 0f),
                new Vector2(175f, 50f), () =>
                {
                    GameSettings.Difficulty = value;
                    refresh();
                });
        }
        refresh();
        return refresh;
    }
}
