using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The High Scores screen: fastest clear times per level, on this computer (Local)
// or for everyone (Global, through Unity Gaming Services). Also where you set your name.
//
// Like the other menus, it builds itself in code. It's added automatically whenever
// the "HighScores" scene loads, so the scene only needs a camera.
public class HighScoresMenu : MonoBehaviour
{
    public const string SceneName = "HighScores";
    private const int VisibleRows = 11; // top 10 + your own row if you're further down

    private static readonly string[] LevelNames = { "Level1", "Level2", "Level3" };
    private static readonly float[] Columns = { -470f, -330f, 90f, 270f, 450f }; // rank, name, time, stars, difficulty

    private string level = LevelNames[0];
    private bool showGlobal;
    private int requestNumber;

    private Button[] levelButtons;
    private Button localButton;
    private Button globalButton;
    private Button backButton;
    private Image[] rowBackgrounds;
    private TextMeshProUGUI[,] cells;
    private TextMeshProUGUI statusText;
    private TMP_InputField nameInput;

    // ---------- Automatic setup ----------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void HookSceneLoads()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == SceneName && FindAnyObjectByType<HighScoresMenu>() == null)
        {
            new GameObject("High Scores Menu").AddComponent<HighScoresMenu>();
        }
    }

    // ---------- Building ----------

    private void Awake()
    {
        Time.timeScale = 1f;
        GlimmerUI.EnsureEventSystem();
        Canvas canvas = GlimmerUI.CreateCanvas("High Scores", 10);

        Sprite[] background = Resources.LoadAll<Sprite>("LanternTreeL");
        if (background.Length > 0)
        {
            Image image = GlimmerUI.CreateImage("Watercolor Tree Background", canvas.transform, Vector2.zero, Vector2.zero, Color.white, background[0]);
            GlimmerUI.Stretch(image.rectTransform);
            image.raycastTarget = false;
        }
        Image dim = GlimmerUI.CreateImage("Dim", canvas.transform, Vector2.zero, Vector2.zero, GlimmerUI.Overlay);
        GlimmerUI.Stretch(dim.rectTransform);

        Transform card = GlimmerUI.CreateImage("High Scores Card", canvas.transform, Vector2.zero, new Vector2(1300f, 920f), GlimmerUI.Ink).transform;

        TextMeshProUGUI title = GlimmerUI.CreateText(card, "HIGH SCORES", new Vector2(0f, 395f), new Vector2(800f, 70f), 50f, GlimmerUI.Paper);
        title.fontStyle = FontStyles.Bold;
        title.characterSpacing = 4f;

        // Level tabs on the left, Local / Global on the right.
        levelButtons = new Button[LevelNames.Length];
        for (int i = 0; i < LevelNames.Length; i++)
        {
            string name = LevelNames[i];
            levelButtons[i] = GlimmerUI.CreateButton(card, "LEVEL " + name.Substring(5), new Vector2(-450f + i * 215f, 315f),
                new Vector2(200f, 52f), () => { level = name; Refresh(); });
        }
        localButton = GlimmerUI.CreateButton(card, "LOCAL", new Vector2(235f, 315f), new Vector2(200f, 52f), () => { showGlobal = false; Refresh(); });
        globalButton = GlimmerUI.CreateButton(card, "GLOBAL", new Vector2(450f, 315f), new Vector2(200f, 52f), () => { showGlobal = true; Refresh(); });

        // Table.
        string[] headers = { "#", "NAME", "TIME", "STARS", "DIFFICULTY" };
        for (int c = 0; c < headers.Length; c++)
        {
            TextMeshProUGUI header = Cell(card, c, 245f, headers[c], GlimmerUI.FireflyGold);
            header.fontSize = 19f;
            header.characterSpacing = 2f;
        }
        GlimmerUI.CreateImage("Header Rule", card, new Vector2(0f, 222f), new Vector2(1120f, 2f), new Color(1f, 0.79f, 0.38f, 0.5f)).raycastTarget = false;

        rowBackgrounds = new Image[VisibleRows];
        cells = new TextMeshProUGUI[VisibleRows, headers.Length];
        for (int r = 0; r < VisibleRows; r++)
        {
            float y = 190f - r * 40f;
            rowBackgrounds[r] = GlimmerUI.CreateImage("Row " + (r + 1), card, new Vector2(0f, y), new Vector2(1120f, 36f), Color.clear);
            rowBackgrounds[r].raycastTarget = false;
            for (int c = 0; c < headers.Length; c++)
            {
                cells[r, c] = Cell(card, c, y, "", GlimmerUI.Paper);
            }
        }

        statusText = GlimmerUI.CreateText(card, "", new Vector2(0f, -268f), new Vector2(1100f, 36f), 20f, new Color(0.93f, 0.88f, 0.73f, 0.7f));

        // Your name.
        GlimmerUI.CreateText(card, "YOUR NAME", new Vector2(-330f, -330f), new Vector2(220f, 40f), 21f, GlimmerUI.FireflyGold).characterSpacing = 2f;
        nameInput = CreateNameInput(card, new Vector2(-20f, -330f), new Vector2(360f, 52f));
        GlimmerUI.CreateButton(card, "SAVE NAME", new Vector2(275f, -330f), new Vector2(200f, 52f), SaveName);

        backButton = GlimmerUI.CreateButton(card, "MAIN MENU", new Vector2(0f, -405f), new Vector2(420f, 60f), Back);
        EventSystem.current.SetSelectedGameObject(backButton.gameObject);
    }

    private TextMeshProUGUI Cell(Transform parent, int column, float y, string value, Color color)
    {
        bool isName = column == 1;
        float width = isName ? 380f : 170f;
        // The name column is left-aligned, so its box starts at the column position.
        Vector2 position = new Vector2(isName ? Columns[column] + width * 0.5f : Columns[column], y);
        TextMeshProUGUI text = GlimmerUI.CreateText(parent, value, position, new Vector2(width, 36f), 22f, color);
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        if (isName) text.alignment = TextAlignmentOptions.Left;
        return text;
    }

    private TMP_InputField CreateNameInput(Transform parent, Vector2 position, Vector2 size)
    {
        GameObject root = GlimmerUI.CreateRect("Name Input", parent, position, size);
        root.SetActive(false); // wire everything up before the input field wakes up
        Image background = root.AddComponent<Image>();
        background.sprite = GlimmerUI.Solid;
        background.color = new Color(0.96f, 0.89f, 0.72f, 0.95f);

        GameObject area = GlimmerUI.CreateRect("Text Area", root.transform, Vector2.zero, Vector2.zero);
        RectTransform areaRect = area.GetComponent<RectTransform>();
        GlimmerUI.Stretch(areaRect);
        areaRect.offsetMin = new Vector2(14f, 4f);
        areaRect.offsetMax = new Vector2(-14f, -4f);
        area.AddComponent<RectMask2D>();

        TextMeshProUGUI placeholder = GlimmerUI.CreateText(area.transform, Leaderboards.DefaultName, Vector2.zero, Vector2.zero, 22f, new Color(0.08f, 0.16f, 0.17f, 0.45f));
        GlimmerUI.Stretch(placeholder.rectTransform);
        placeholder.alignment = TextAlignmentOptions.Left;
        placeholder.fontStyle = FontStyles.Italic;

        TextMeshProUGUI text = GlimmerUI.CreateText(area.transform, "", Vector2.zero, Vector2.zero, 22f, GlimmerUI.Ink);
        GlimmerUI.Stretch(text.rectTransform);
        text.alignment = TextAlignmentOptions.Left;
        text.textWrappingMode = TextWrappingModes.NoWrap;

        TMP_InputField input = root.AddComponent<TMP_InputField>();
        input.targetGraphic = background;
        input.textViewport = areaRect;
        input.textComponent = text;
        input.placeholder = placeholder;
        input.fontAsset = GlimmerUI.Font;
        input.pointSize = 22f;
        input.characterLimit = 20;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.onValidateInput = (value, index, c) => char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '\0';
        input.onSubmit.AddListener(_ => SaveName());
        input.text = SaveSystem.Data.playerName;
        root.SetActive(true);
        return input;
    }

    // ---------- Behaviour ----------

    private void Start() => Refresh();

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && !nameInput.isFocused) Back();
    }

    private void SaveName()
    {
        Leaderboards.PlayerName = nameInput.text; // also updates the global name
        nameInput.text = SaveSystem.Data.playerName;
        statusText.text = "Name saved as " + Leaderboards.PlayerName + ". New scores will use it.";
    }

    private async void Refresh()
    {
        for (int i = 0; i < levelButtons.Length; i++) GlimmerUI.SetChosen(levelButtons[i], LevelNames[i] == level);
        GlimmerUI.SetChosen(localButton, !showGlobal);
        GlimmerUI.SetChosen(globalButton, showGlobal);

        int request = ++requestNumber;
        if (!showGlobal)
        {
            List<LeaderboardRow> local = LocalLeaderboard.Rows(level);
            Show(local);
            statusText.text = local.Count == 0
                ? "No runs yet. Finish this level to set a time."
                : "Your best runs on this computer.";
            return;
        }

        Show(null);
        statusText.text = "Connecting to the global leaderboard...";
        List<LeaderboardRow> rows = await GlobalLeaderboard.GetRowsAsync(level);
        if (this == null || request != requestNumber) return; // left the screen or switched tabs meanwhile

        if (rows == null)
        {
            statusText.text = (GlobalLeaderboard.LastError ?? "Couldn't load the global board.") + " Showing nothing for now.";
            return;
        }
        Show(rows);
        int waiting = SaveSystem.Data.pendingGlobalScores.Count;
        statusText.text = rows.Count == 0 ? "No global times yet. Be the first!"
            : waiting > 0 ? waiting + " of your scores are still waiting to upload."
            : "Fastest fireflies everywhere. Your row is highlighted.";
    }

    private void Show(List<LeaderboardRow> rows)
    {
        for (int r = 0; r < VisibleRows; r++)
        {
            LeaderboardRow row = rows != null && r < rows.Count ? rows[r] : null;
            bool gap = row != null && r > 0 && row.Rank > rows[r - 1].Rank + 1; // your row, far below the top 10
            cells[r, 0].text = row == null ? "" : (gap ? "... " : "") + row.Rank;
            cells[r, 1].text = row == null ? "" : row.Name + (row.IsMe ? "  (you)" : "");
            cells[r, 2].text = row == null ? "" : Leaderboards.FormatTime(row.Time);
            cells[r, 3].text = row == null || row.Stars <= 0 ? "" : row.Stars + " / 3";
            cells[r, 4].text = row == null ? "" : row.Difficulty.ToUpperInvariant();

            Color textColor = row != null && row.IsMe ? GlimmerUI.FireflyGold : GlimmerUI.Paper;
            for (int c = 1; c < cells.GetLength(1); c++) cells[r, c].color = textColor;
            cells[r, 0].color = row != null && row.Rank <= 3 ? GlimmerUI.FireflyGold : GlimmerUI.Paper;
            rowBackgrounds[r].color = row == null ? Color.clear
                : row.IsMe ? new Color(1f, 0.79f, 0.38f, 0.14f)
                : r % 2 == 0 ? new Color(1f, 1f, 1f, 0.035f) : Color.clear;
        }
    }

    private void Back() => SceneManager.LoadScene("MainMenu");
}
