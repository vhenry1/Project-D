using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

// The upgrade shop: spend pollen collected in levels on permanent upgrades.
// Opened from level select. Purchases are saved immediately.
public class UpgradeShopMenu : MonoBehaviour
{
    private TextMeshProUGUI pollenText;
    private Button[] buyButtons;
    private Image[][] pips;
    private Button backButton;

    public static GameObject Create(Transform parent, UnityAction onBack)
    {
        GameObject card = GlimmerUI.CreateModal(parent, "Upgrade Shop", new Vector2(980f, 820f), out GameObject overlay);
        UpgradeShopMenu menu = overlay.AddComponent<UpgradeShopMenu>();
        menu.Build(card.transform, onBack);
        overlay.SetActive(false);
        return overlay;
    }

    private void Build(Transform card, UnityAction onBack)
    {
        GlimmerUI.CreateText(card, "UPGRADE SHOP", new Vector2(0f, 345f), new Vector2(700f, 70f), 48f, GlimmerUI.Paper).fontStyle = FontStyles.Bold;
        pollenText = GlimmerUI.CreateText(card, "", new Vector2(0f, 280f), new Vector2(700f, 40f), 26f, GlimmerUI.FireflyGold);
        pollenText.characterSpacing = 3f;
        GlimmerUI.CreateText(card, "Collect pollen in levels and finish them to bring it home.", new Vector2(0f, 240f),
            new Vector2(760f, 30f), 18f, new Color(0.93f, 0.88f, 0.73f, 0.75f));

        UpgradeDefinition[] all = Upgrades.All;
        buyButtons = new Button[all.Length];
        pips = new Image[all.Length][];
        for (int i = 0; i < all.Length; i++)
        {
            UpgradeDefinition upgrade = all[i];
            float y = 150f - i * 110f;

            GlimmerUI.CreateImage("Row", card, new Vector2(0f, y), new Vector2(900f, 96f), new Color(1f, 1f, 1f, 0.05f));

            TextMeshProUGUI name = GlimmerUI.CreateText(card, upgrade.Name, new Vector2(-215f, y + 16f), new Vector2(440f, 36f), 26f, GlimmerUI.Paper);
            name.alignment = TextAlignmentOptions.Left;
            name.fontStyle = FontStyles.Bold;
            name.characterSpacing = 2f;
            TextMeshProUGUI description = GlimmerUI.CreateText(card, upgrade.Description, new Vector2(-215f, y - 20f), new Vector2(440f, 30f), 19f,
                new Color(0.93f, 0.88f, 0.73f, 0.8f));
            description.alignment = TextAlignmentOptions.Left;

            pips[i] = new Image[upgrade.MaxLevel];
            for (int p = 0; p < upgrade.MaxLevel; p++)
            {
                pips[i][p] = GlimmerUI.CreateImage("Level Pip", card, new Vector2(60f + p * 34f, y), new Vector2(24f, 24f),
                    GlimmerUI.MedalUnfound, GlimmerUI.Circle);
            }

            buyButtons[i] = GlimmerUI.CreateButton(card, "BUY", new Vector2(320f, y), new Vector2(220f, 56f), () =>
            {
                Upgrades.TryBuy(upgrade);
                Refresh();
            });
        }

        backButton = GlimmerUI.CreateButton(card, "BACK", new Vector2(0f, -330f), onBack);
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
        if (pollenText == null) return;
        pollenText.text = "POLLEN: " + Upgrades.Pollen;
        UpgradeDefinition[] all = Upgrades.All;
        for (int i = 0; i < all.Length; i++)
        {
            UpgradeDefinition upgrade = all[i];
            for (int p = 0; p < pips[i].Length; p++)
            {
                pips[i][p].color = p < upgrade.Level ? GlimmerUI.FireflyGold : GlimmerUI.MedalUnfound;
            }
            GlimmerUI.SetLabel(buyButtons[i], upgrade.IsMaxed ? "MAXED" : "BUY  ·  " + upgrade.NextCost);
            buyButtons[i].interactable = Upgrades.CanBuy(upgrade);
        }
    }
}
