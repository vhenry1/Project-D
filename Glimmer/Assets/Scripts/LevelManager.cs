using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum RunState { Playing, Paused, Won, Lost }

// One owner for the state of a level run: playing, paused, won, or lost.
// It also builds the in-level UI in code (HUD, pause menu, game over, level complete)
// and handles checkpoints and respawning.
//
// You don't have to add this to a scene: any scene with a PlayerController gets a
// LevelManager automatically (see Bootstrap below), and the player gets a GlowMeter
// and LightPulse if they're missing. Add it yourself only if you want to tweak values.
public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance { get; private set; }

    [SerializeField] private string levelSelectScene = "LevelSelect";
    [SerializeField] private string mainMenuScene = "MainMenu";
    [Tooltip("Seconds the control hints stay on screen at the start of a level.")]
    [SerializeField] private float hintSeconds = 8f;
    [Tooltip("Rescuing every firefly in the level completes it.")]
    [SerializeField] private bool winWhenAllFirefliesRescued = true;
    [Tooltip("Seconds the level complete screen shows before returning to level select.")]
    [SerializeField] private float returnToLevelSelectDelay = 3f;

    /// <summary>Fireflies rescued during this run of the level.</summary>
    public int FirefliesThisRun { get; private set; }
    /// <summary>Fireflies placed in this level when it started.</summary>
    public int FirefliesInLevel { get; private set; }
    /// <summary>Pollen collected this run (added to the saved total when the level is completed).</summary>
    public int PollenThisRun { get; private set; }
    public int PollenInLevel { get; private set; }
    public LevelRestoration Restoration { get; private set; }
    /// <summary>Seconds spent playing this run (pauses don't count). Used for the leaderboards.</summary>
    public float RunTime { get; private set; }

    public RunState State { get; private set; } = RunState.Playing;
    public event Action<RunState> StateChanged;

    private PlayerController player;
    private GlowMeter glow;
    private Checkpoint currentCheckpoint;
    private Vector3 respawnPoint;
    private Vector3 levelStartPoint;
    private string levelName;

    // UI
    private Image glowFill;
    private Image glowFlash;
    private TextMeshProUGUI fireflyText;
    private Image[] fireflyMedals;
    private TextMeshProUGUI hintText;
    private GameObject pauseOverlay;
    private GameObject gameOverOverlay;
    private GameObject completeOverlay;
    private TextMeshProUGUI completeFireflyText;
    private Image[] completeMedals;
    private Button resumeButton;
    private Button retryButton;
    private Button completeFirstButton;
    private TextMeshProUGUI pollenText;
    private TextMeshProUGUI restoredText;
    private TextMeshProUGUI completeStatsText;
    private GameObject muralPopup;
    private TextMeshProUGUI muralTitle;
    private TextMeshProUGUI muralStory;
    private float muralTimer;
    private float hintTimer;
    private float flashTimer;

    // ---------- Automatic setup ----------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        SetUpScene();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SetUpScene();
    }

    private static void SetUpScene()
    {
        Time.timeScale = 1f; // never carry a pause over into a new scene
        if (FindAnyObjectByType<LevelManager>() != null || FindAnyObjectByType<PlayerController>() == null)
        {
            return;
        }
        new GameObject("Level Manager").AddComponent<LevelManager>();
    }

    // ---------- Lifecycle ----------

    private void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        levelName = SceneManager.GetActiveScene().name;

        player = FindAnyObjectByType<PlayerController>();
        if (player == null)
        {
            Debug.LogError("LevelManager needs a PlayerController in the scene.");
            enabled = false;
            return;
        }

        // (Unity objects shouldn't use ??, so check for null the long way.)
        glow = player.GetComponent<GlowMeter>();
        if (glow == null) glow = player.gameObject.AddComponent<GlowMeter>();
        LightPulse pulse = player.GetComponent<LightPulse>();
        if (pulse == null) pulse = player.gameObject.AddComponent<LightPulse>();
        respawnPoint = player.transform.position;
        levelStartPoint = player.transform.position;
        FirefliesInLevel = FindObjectsByType<FireflyCollectible>(FindObjectsSortMode.None).Length;
        PollenInLevel = FindObjectsByType<PollenPickup>(FindObjectsSortMode.None).Length;

        // Difficulty, shop upgrades, and the chosen glow color.
        glow.DrainPerSecond *= GameSettings.DrainMultiplier;
        glow.DamageMultiplier = GameSettings.DamageMultiplier;
        Upgrades.ApplyTo(player, glow, pulse);
        UnityEngine.Rendering.Universal.Light2D playerLight = player.GetComponent<UnityEngine.Rendering.Universal.Light2D>();
        if (playerLight != null) playerLight.color = GameSettings.GlowColor;

        // The grey-to-color shift.
        Restoration = gameObject.AddComponent<LevelRestoration>();

        // Firefly art (lost fireflies copy it in their Start), sounds, and particles.
        FireflyArt.Apply(player.gameObject);
        GameAudio.HookLevel(player, glow, pulse, this);
        gameObject.AddComponent<GameEffects>().Hook(player, glow, pulse);

        GlimmerUI.EnsureEventSystem();
        BuildHud();
        BuildPauseMenu();
        BuildGameOver();
        BuildLevelComplete();

        glow.GlowChanged += OnGlowChanged;
        glow.GlowEmptied += Lose;
        glow.Damaged += OnDamaged;
        FireflyCollectible.Collected += OnFireflyCollected;
        PollenPickup.Collected += OnPollenCollected;
        MuralLibrary.Found += OnMuralFound;
        Restoration.ProgressChanged += OnRestorationChanged;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (glow != null)
        {
            glow.GlowChanged -= OnGlowChanged;
            glow.GlowEmptied -= Lose;
            glow.Damaged -= OnDamaged;
        }
        FireflyCollectible.Collected -= OnFireflyCollected;
        PollenPickup.Collected -= OnPollenCollected;
        MuralLibrary.Found -= OnMuralFound;
        Time.timeScale = 1f;
    }

    private void Start()
    {
        OnGlowChanged(glow.Glow, glow.MaxGlow);
        RefreshFireflies();
        RefreshPollen();
        OnRestorationChanged(0f);
        hintTimer = hintSeconds;
    }

    private void Update()
    {
        if (State == RunState.Playing) RunTime += Time.deltaTime;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.pKey.wasPressedThisFrame))
        {
            if (State == RunState.Playing) Pause();
            else if (State == RunState.Paused) Resume();
        }

        // Fade out the control hints. Unscaled so they don't freeze while paused.
        if (hintTimer > 0f)
        {
            hintTimer -= Time.unscaledDeltaTime;
            hintText.alpha = Mathf.Clamp01(hintTimer);
        }

        // Red-ish flash on the glow bar when hit.
        if (flashTimer > 0f)
        {
            flashTimer -= Time.unscaledDeltaTime;
            glowFlash.color = new Color(1f, 0.35f, 0.3f, Mathf.Clamp01(flashTimer / 0.3f) * 0.8f);
        }

        // Mural popup fades out after a few seconds.
        if (muralTimer > 0f)
        {
            muralTimer -= Time.unscaledDeltaTime;
            muralPopup.GetComponent<CanvasGroup>().alpha = Mathf.Clamp01(muralTimer);
            if (muralTimer <= 0f) muralPopup.SetActive(false);
        }
    }

    // ---------- State changes ----------

    public void Pause()
    {
        if (State != RunState.Playing) return;
        SetState(RunState.Paused);
        Time.timeScale = 0f;
        player.InputLocked = true;
        pauseOverlay.SetActive(true);
        EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
    }

    public void Resume()
    {
        if (State != RunState.Paused) return;
        pauseOverlay.SetActive(false);
        Time.timeScale = 1f;
        player.InputLocked = false;
        SetState(RunState.Playing);
    }

    public void Lose()
    {
        if (State != RunState.Playing) return;
        SetState(RunState.Lost);
        Time.timeScale = 0f;
        player.InputLocked = true;
        gameOverOverlay.SetActive(true);
        EventSystem.current.SetSelectedGameObject(retryButton.gameObject);
    }

    public void Win()
    {
        if (State != RunState.Playing) return;
        SetState(RunState.Won);
        int stars = 1
                    + (FirefliesThisRun >= FireflyProgress.MaxFirefliesPerLevel ? 1 : 0)
                    + (PollenInLevel > 0 && PollenThisRun >= Mathf.CeilToInt(PollenInLevel * 0.8f) ? 1 : 0);
        if (FireflyProgress.IsLevelScene(levelName))
        {
            // Bank the pollen and remember the best result.
            LevelRecord record = SaveSystem.GetLevel(levelName, true);
            record.bestStars = Mathf.Max(record.bestStars, stars);
            record.bestPollen = Mathf.Max(record.bestPollen, PollenThisRun);
            SaveSystem.Data.pollen += PollenThisRun;
            FireflyProgress.MarkLevelCompleted(levelName); // also saves
        }
        completeStatsText.text = "POLLEN " + PollenThisRun + " / " + PollenInLevel + "   ·   " + stars + " / 3 STARS"
                                 + "\nTIME " + Leaderboards.FormatTime(RunTime) + LeaderboardNote(stars);
        Time.timeScale = 0f;
        player.InputLocked = true;
        UpdateMedals(completeFireflyText, completeMedals, "FIREFLIES RESCUED: ");
        completeOverlay.SetActive(true);
        EventSystem.current.SetSelectedGameObject(completeFirstButton.gameObject);
        StartCoroutine(ReturnToLevelSelectAfterDelay());
    }

    /// <summary>Saves the run to the local and global leaderboards and returns a line for the complete screen.</summary>
    private string LeaderboardNote(int stars)
    {
        if (!FireflyProgress.IsLevelScene(levelName)) return "";
        float? previousBest = LocalLeaderboard.BestTime(levelName);
        int place = Leaderboards.Submit(levelName, RunTime, stars, PollenThisRun);
        if (previousBest == null || RunTime < previousBest.Value) return "   ·   NEW BEST TIME!";
        return place > 0 ? "   ·   #" + place + " ON YOUR BOARD" : "";
    }

    private System.Collections.IEnumerator ReturnToLevelSelectAfterDelay()
    {
        // Realtime, because the game is paused (timeScale 0) on the complete screen.
        yield return new WaitForSecondsRealtime(returnToLevelSelectDelay);
        GoToLevelSelect();
    }

    private void SetState(RunState state)
    {
        State = state;
        StateChanged?.Invoke(state);
    }

    // ---------- Checkpoints and respawning ----------

    public void SetCheckpoint(Checkpoint checkpoint)
    {
        if (currentCheckpoint != null) currentCheckpoint.SetActiveLook(false);
        currentCheckpoint = checkpoint;
        checkpoint.SetActiveLook(true);
        respawnPoint = checkpoint.RespawnPosition;
    }

    /// <summary>Called by KillZone: falling off the level sends you back to the very beginning
    /// (not the last checkpoint) and costs some glow. Rescued fireflies and pollen are kept.</summary>
    public void PlayerFell(float glowPenalty)
    {
        if (State != RunState.Playing) return;
        player.Teleport(levelStartPoint);
        glow.TakeDamage(glowPenalty);
    }

    /// <summary>Game over "Try Again": full glow, back at the last checkpoint, same run.</summary>
    public void RetryFromCheckpoint()
    {
        gameOverOverlay.SetActive(false);
        player.Teleport(respawnPoint);
        glow.ResetGlow();
        Time.timeScale = 1f;
        player.InputLocked = false;
        SetState(RunState.Playing);
    }

    public void RestartLevel() => LoadScene(levelName);
    public void GoToLevelSelect() => LoadScene(levelSelectScene);
    public void GoToMainMenu() => LoadScene(mainMenuScene);

    private void LoadScene(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    private string NextLevelScene()
    {
        if (!levelName.StartsWith("Level") || !int.TryParse(levelName.Substring(5), out int number)) return null;
        string next = "Level" + (number + 1);
        return Application.CanStreamedLevelBeLoaded(next) ? next : null;
    }

    // ---------- HUD events ----------

    private void OnGlowChanged(float value, float max)
    {
        if (glowFill != null) glowFill.fillAmount = max > 0f ? value / max : 0f;
    }

    private void OnDamaged() => flashTimer = 0.3f;

    private void OnFireflyCollected(FireflyCollectible firefly)
    {
        FirefliesThisRun++;
        RefreshFireflies();
        if (winWhenAllFirefliesRescued && FirefliesInLevel > 0 && FirefliesThisRun >= FirefliesInLevel)
        {
            Win();
        }
    }

    private void OnPollenCollected(PollenPickup pollen)
    {
        PollenThisRun++;
        RefreshPollen();
    }

    private void RefreshPollen()
    {
        int murals = MuralLibrary.CountFound(levelName);
        int muralTotal = MuralLibrary.CountInLevel(levelName);
        pollenText.text = "POLLEN " + PollenThisRun + " / " + PollenInLevel
                          + (muralTotal > 0 ? "   ·   MURALS " + murals + " / " + muralTotal : "");
    }

    private void OnRestorationChanged(float progress)
    {
        restoredText.text = "FOREST RESTORED " + Mathf.RoundToInt(progress * 100f) + "%";
    }

    private void OnMuralFound(MuralInfo mural)
    {
        muralTitle.text = "MURAL FOUND  ·  " + mural.Title.ToUpperInvariant();
        muralStory.text = mural.Story;
        muralPopup.SetActive(true);
        muralTimer = 7f;
        RefreshPollen();
    }

    private void RefreshFireflies() => UpdateMedals(fireflyText, fireflyMedals, "FIREFLIES ");

    private void UpdateMedals(TextMeshProUGUI label, Image[] medals, string prefix)
    {
        int found = FirefliesThisRun;
        int total = Mathf.Max(FirefliesInLevel, FireflyProgress.MaxFirefliesPerLevel);
        label.text = prefix + found + " / " + total;
        for (int i = 0; i < medals.Length; i++)
        {
            medals[i].color = found > i ? GlimmerUI.FireflyGold : GlimmerUI.MedalUnfound;
        }
    }

    // ---------- UI building ----------

    private void BuildHud()
    {
        Canvas canvas = GlimmerUI.CreateCanvas("HUD", 10);
        Transform root = canvas.transform;

        // Glow bar (top left)
        GameObject panel = GlimmerUI.CreateRect("Glow Panel", root, new Vector2(40f, -36f), new Vector2(460f, 120f));
        GlimmerUI.Anchor(panel.GetComponent<RectTransform>(), new Vector2(0f, 1f));

        TextMeshProUGUI glowLabel = GlimmerUI.CreateText(panel.transform, "GLOW", new Vector2(-170f, 30f), new Vector2(120f, 36f), 24f, GlimmerUI.Paper);
        glowLabel.fontStyle = FontStyles.Bold;
        glowLabel.characterSpacing = 4f;
        glowLabel.alignment = TextAlignmentOptions.Left;

        GlimmerUI.CreateImage("Glow Bar Back", panel.transform, new Vector2(0f, -8f), new Vector2(440f, 26f), GlimmerUI.Ink);
        glowFill = GlimmerUI.CreateImage("Glow Bar Fill", panel.transform, new Vector2(0f, -8f), new Vector2(432f, 18f), GlimmerUI.FireflyGold);
        glowFill.type = Image.Type.Filled;
        glowFill.fillMethod = Image.FillMethod.Horizontal;
        glowFlash = GlimmerUI.CreateImage("Glow Bar Flash", panel.transform, new Vector2(0f, -8f), new Vector2(440f, 26f), Color.clear);
        restoredText = GlimmerUI.CreateText(panel.transform, "", new Vector2(0f, -44f), new Vector2(440f, 30f), 18f, new Color(0.93f, 0.88f, 0.73f, 0.85f));
        restoredText.alignment = TextAlignmentOptions.Left;
        restoredText.characterSpacing = 2f;

        // Firefly counter (top right)
        GameObject fireflies = GlimmerUI.CreateRect("Firefly Panel", root, new Vector2(-40f, -36f), new Vector2(360f, 120f));
        GlimmerUI.Anchor(fireflies.GetComponent<RectTransform>(), new Vector2(1f, 1f));
        fireflyText = GlimmerUI.CreateText(fireflies.transform, "", new Vector2(0f, 30f), new Vector2(360f, 36f), 24f, GlimmerUI.Paper);
        fireflyText.fontStyle = FontStyles.Bold;
        fireflyText.characterSpacing = 3f;
        fireflyText.alignment = TextAlignmentOptions.Right;
        fireflyMedals = BuildMedals(fireflies.transform, new Vector2(60f, -16f), 34f, 50f);
        pollenText = GlimmerUI.CreateText(fireflies.transform, "", new Vector2(-20f, -58f), new Vector2(420f, 30f), 18f, GlimmerUI.FireflyGold);
        pollenText.alignment = TextAlignmentOptions.Right;
        pollenText.characterSpacing = 2f;

        // Mural popup (bottom center), shown when a mural is found.
        muralPopup = GlimmerUI.CreateRect("Mural Popup", root, new Vector2(0f, 120f), new Vector2(900f, 130f));
        GlimmerUI.Anchor(muralPopup.GetComponent<RectTransform>(), new Vector2(0.5f, 0f));
        muralPopup.AddComponent<CanvasGroup>();
        Image popupBack = muralPopup.AddComponent<Image>();
        popupBack.sprite = GlimmerUI.Solid;
        popupBack.color = GlimmerUI.Ink;
        popupBack.raycastTarget = false;
        muralTitle = GlimmerUI.CreateText(muralPopup.transform, "", new Vector2(0f, 34f), new Vector2(860f, 36f), 24f, GlimmerUI.FireflyGold);
        muralTitle.fontStyle = FontStyles.Bold;
        muralTitle.characterSpacing = 2f;
        muralStory = GlimmerUI.CreateText(muralPopup.transform, "", new Vector2(0f, -18f), new Vector2(840f, 64f), 20f, GlimmerUI.Paper);
        muralPopup.SetActive(false);

        // Control hints (bottom center), fade out after a few seconds
        hintText = GlimmerUI.CreateText(root, "A/D MOVE   ·   SPACE JUMP (HOLD TO HOVER)   ·   SHIFT DASH   ·   E / CLICK LIGHT PULSE   ·   LIGHT LANTERNS TO RESTORE THE FOREST",
            new Vector2(0f, 50f), new Vector2(1600f, 40f), 22f, new Color(0.93f, 0.88f, 0.73f, 0.9f));
        GlimmerUI.Anchor(hintText.rectTransform, new Vector2(0.5f, 0f));
        hintText.characterSpacing = 2f;
    }

    private Image[] BuildMedals(Transform parent, Vector2 firstPosition, float size, float spacing)
    {
        Image[] medals = new Image[FireflyProgress.MaxFirefliesPerLevel];
        for (int i = 0; i < medals.Length; i++)
        {
            medals[i] = GlimmerUI.CreateImage("Firefly Medal " + (i + 1), parent,
                firstPosition + new Vector2(i * spacing, 0f), new Vector2(size, size), GlimmerUI.MedalUnfound, GlimmerUI.Circle);
        }
        return medals;
    }

    private void BuildPauseMenu()
    {
        Canvas canvas = GlimmerUI.CreateCanvas("Pause Menu", 20);
        GameObject card = GlimmerUI.CreateModal(canvas.transform, "Pause", new Vector2(680f, 640f), out pauseOverlay);
        GlimmerUI.CreateText(card.transform, "PAUSED", new Vector2(0f, 245f), new Vector2(560f, 70f), 48f, GlimmerUI.Paper).fontStyle = FontStyles.Bold;
        GlimmerUI.CreateText(card.transform, "MASTER VOLUME", new Vector2(0f, 170f), new Vector2(440f, 40f), 22f, GlimmerUI.FireflyGold).characterSpacing = 2f;
        GlimmerUI.CreateVolumeSlider(card.transform, new Vector2(0f, 120f));
        resumeButton = GlimmerUI.CreateButton(card.transform, "RESUME", new Vector2(0f, 30f), Resume);
        GlimmerUI.CreateButton(card.transform, "RESTART LEVEL", new Vector2(0f, -55f), RestartLevel);
        GlimmerUI.CreateButton(card.transform, "LEVEL SELECT", new Vector2(0f, -140f), GoToLevelSelect);
        GlimmerUI.CreateButton(card.transform, "MAIN MENU", new Vector2(0f, -225f), GoToMainMenu);
        pauseOverlay.SetActive(false);
    }

    private void BuildGameOver()
    {
        Canvas canvas = GlimmerUI.CreateCanvas("Game Over Menu", 30);
        GameObject card = GlimmerUI.CreateModal(canvas.transform, "Game Over", new Vector2(720f, 560f), out gameOverOverlay);
        GlimmerUI.CreateText(card.transform, "YOUR LIGHT WENT OUT", new Vector2(0f, 200f), new Vector2(640f, 70f), 44f, GlimmerUI.Paper).fontStyle = FontStyles.Bold;
        GlimmerUI.CreateText(card.transform, "The shadows close in... but a small spark remains.", new Vector2(0f, 125f), new Vector2(620f, 50f), 22f, GlimmerUI.FireflyGold);
        retryButton = GlimmerUI.CreateButton(card.transform, "TRY AGAIN", new Vector2(0f, 20f), RetryFromCheckpoint);
        GlimmerUI.CreateButton(card.transform, "RESTART LEVEL", new Vector2(0f, -65f), RestartLevel);
        GlimmerUI.CreateButton(card.transform, "LEVEL SELECT", new Vector2(0f, -150f), GoToLevelSelect);
        gameOverOverlay.SetActive(false);
    }

    private void BuildLevelComplete()
    {
        Canvas canvas = GlimmerUI.CreateCanvas("Level Complete Menu", 30);
        GameObject card = GlimmerUI.CreateModal(canvas.transform, "Level Complete", new Vector2(720f, 640f), out completeOverlay);
        GlimmerUI.CreateText(card.transform, "THE LANTERN IS LIT", new Vector2(0f, 220f), new Vector2(640f, 70f), 46f, GlimmerUI.Paper).fontStyle = FontStyles.Bold;
        completeFireflyText = GlimmerUI.CreateText(card.transform, "", new Vector2(0f, 145f), new Vector2(560f, 42f), 22f, GlimmerUI.FireflyGold);
        completeFireflyText.characterSpacing = 2f;
        completeMedals = BuildMedals(card.transform, new Vector2(-100f, 75f), 64f, 100f);
        completeStatsText = GlimmerUI.CreateText(card.transform, "", new Vector2(0f, 4f), new Vector2(640f, 62f), 20f, GlimmerUI.Paper);
        completeStatsText.characterSpacing = 2f;
        GlimmerUI.CreateText(card.transform, "Returning to level select...", new Vector2(0f, -18f), new Vector2(560f, 30f), 17f,
            new Color(0.93f, 0.88f, 0.73f, 0.7f));

        string next = NextLevelScene();
        float y = -75f;
        if (next != null)
        {
            completeFirstButton = GlimmerUI.CreateButton(card.transform, "NEXT LEVEL", new Vector2(0f, y), () => LoadScene(next));
            y -= 85f;
        }
        Button select = GlimmerUI.CreateButton(card.transform, "LEVEL SELECT", new Vector2(0f, y), GoToLevelSelect);
        if (completeFirstButton == null) completeFirstButton = select;
        GlimmerUI.CreateButton(card.transform, "MAIN MENU", new Vector2(0f, y - 85f), GoToMainMenu);
        completeOverlay.SetActive(false);
    }
}
