using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

// Memory gallery: reread every mural you've found. Unfound murals show which level they're in.
public class GalleryMenu : MonoBehaviour
{
    private TextMeshProUGUI countText;
    private TextMeshProUGUI[] titles;
    private TextMeshProUGUI[] stories;
    private Image[] tiles;
    private Button backButton;

    public static GameObject Create(Transform parent, UnityAction onBack)
    {
        GameObject card = GlimmerUI.CreateModal(parent, "Memory Gallery", new Vector2(1300f, 1010f), out GameObject overlay);
        GalleryMenu menu = overlay.AddComponent<GalleryMenu>();
        menu.Build(card.transform, onBack);
        overlay.SetActive(false);
        return overlay;
    }

    private void Build(Transform card, UnityAction onBack)
    {
        GlimmerUI.CreateText(card, "MEMORY GALLERY", new Vector2(0f, 455f), new Vector2(800f, 70f), 48f, GlimmerUI.Paper).fontStyle = FontStyles.Bold;
        countText = GlimmerUI.CreateText(card, "", new Vector2(0f, 400f), new Vector2(700f, 36f), 22f, GlimmerUI.FireflyGold);
        countText.characterSpacing = 2f;

        MuralInfo[] all = MuralLibrary.All;
        titles = new TextMeshProUGUI[all.Length];
        stories = new TextMeshProUGUI[all.Length];
        tiles = new Image[all.Length];
        for (int i = 0; i < all.Length; i++)
        {
            int column = i % 3;
            int row = i / 3;
            // Three rows (one per level) of three murals.
            Vector2 center = new Vector2((column - 1) * 410f, 250f - row * 220f);
            tiles[i] = GlimmerUI.CreateImage("Mural Tile", card, center, new Vector2(390f, 205f), new Color(1f, 1f, 1f, 0.05f));

            GlimmerUI.CreateText(tiles[i].transform, "LEVEL " + all[i].Level.Substring(5) + "  ·  MURAL " + (i % 3 + 1),
                new Vector2(0f, 82f), new Vector2(360f, 26f), 15f, new Color(0.93f, 0.88f, 0.73f, 0.6f)).characterSpacing = 2f;
            titles[i] = GlimmerUI.CreateText(tiles[i].transform, "", new Vector2(0f, 50f), new Vector2(360f, 36f), 22f, GlimmerUI.FireflyGold);
            titles[i].fontStyle = FontStyles.Bold;
            stories[i] = GlimmerUI.CreateText(tiles[i].transform, "", new Vector2(0f, -38f), new Vector2(360f, 120f), 17f, GlimmerUI.Paper);
        }

        backButton = GlimmerUI.CreateButton(card, "BACK", new Vector2(0f, -440f), onBack);
    }

    private void OnEnable()
    {
        Refresh();
        if (EventSystem.current != null && backButton != null)
        {
            EventSystem.current.SetSelectedGameObject(backButton.gameObject);
        }
    }

    private void Refresh()
    {
        if (countText == null) return;
        MuralInfo[] all = MuralLibrary.All;
        countText.text = "MURALS FOUND: " + MuralLibrary.CountFound() + " / " + all.Length;
        for (int i = 0; i < all.Length; i++)
        {
            bool found = all[i].IsFound;
            titles[i].text = found ? all[i].Title : "???";
            titles[i].color = found ? GlimmerUI.FireflyGold : GlimmerUI.MedalUnfound;
            stories[i].text = found ? all[i].Story : "Hidden somewhere in Level " + all[i].Level.Substring(5) + ".\nOnly your glow can reveal it.";
            stories[i].color = found ? GlimmerUI.Paper : new Color(0.93f, 0.88f, 0.73f, 0.45f);
            tiles[i].color = found ? new Color(1f, 0.79f, 0.38f, 0.08f) : new Color(1f, 1f, 1f, 0.04f);
        }
    }
}
