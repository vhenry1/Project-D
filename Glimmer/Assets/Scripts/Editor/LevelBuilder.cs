using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Random = System.Random;

// Builds Glimmer's levels from code: long moonlit forests made of floating islands from the
// Forest sprite pack, with parallax backgrounds, decorations, and all the gameplay pieces
// (glowing flowers, light platforms, sleeping plants, shadow creatures, checkpoints, lanterns,
// hidden murals, pollen, a pit kill zone, and 3 lost fireflies).
//
// Menu: Glimmer > Rebuild Level 1 / 2 / 3. Each keeps the Player, Main Camera and
// CinemachineCamera and replaces everything else in that scene, so hand-made changes are lost.
// Levels 2 and 3 start as a copy of Level 1's player and cameras if it doesn't have a player yet.
public static class LevelBuilder
{
    private const string SpriteFolder = "Assets/Forest sprite pack/Sprites/";
    private const string UrpMaterials = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/";
    private const string Level1Path = "Assets/Scenes/Level1.unity";
    private const string Level2Path = "Assets/Scenes/Level2.unity";
    public const string Level3Path = "Assets/Scenes/Level3.unity";
    private static readonly HashSet<string> KeepObjects = new HashSet<string> { "Player", "Main Camera", "CinemachineCamera" };
    private const float CameraSize = 8f;

    // Paint colors for the murals.
    private static readonly Color Gold = new Color(1f, 0.82f, 0.45f, 1f);
    private static readonly Color Teal = new Color(0.5f, 0.92f, 0.82f, 1f);
    private static readonly Color Rose = new Color(1f, 0.6f, 0.72f, 1f);
    private static readonly Color Ink = new Color(0.08f, 0.04f, 0.13f, 1f);
    private static readonly Color Ember = new Color(1f, 0.35f, 0.45f, 1f);

    private class Theme
    {
        public string ScenePath;
        public string SceneName;
        public string RootName;
        public Vector3 PlayerStart;
        public float EndX;
        public int Seed;
        public Color Background;
        public Color Sky;
        public Color Moonlight;
        public float MoonlightIntensity;
        public Vector2 MoonOffset;
        public float MoonSize;
        public Color Mountains;
        public Color Hills;
        public Color Misty;
        public Color Near;
        public Color Fog;
        public Color MoteA;
        public Color MoteB;
        public bool Clouds;     // drifting clouds in the sky (the high climb in Level 3)
        public Action Layout;
    }

    private static Theme theme;
    private static Material litMaterial;
    private static Material unlitMaterial;
    private static Transform root;
    private static Random rng;
    private static Transform ground;
    private static Transform decor;
    private static Transform play;
    private static int fireflyCount;
    private static readonly List<Vector2> surfaces = new List<Vector2>(); // (x, top) of every island, for previews

    // ---------- entry points ----------

    [MenuItem("Glimmer/Rebuild Level 1")]
    private static void BuildLevel1FromMenu() => BuildFromMenu(Level1Theme());

    [MenuItem("Glimmer/Rebuild Level 2")]
    private static void BuildLevel2FromMenu() => BuildFromMenu(Level2Theme());

    [MenuItem("Glimmer/Rebuild Level 3")]
    private static void BuildLevel3FromMenu() => BuildFromMenu(Level3Theme());

    /// <summary>Levels 2 and 3, which LevelAutoBuild keeps up to date. (Level 1 isn't here:
    /// it has hand-made changes, so it's only ever rebuilt from the menu.)</summary>
    public static (string scenePath, string rootName)[] AutoBuiltLevels() => new[]
    {
        (Level2Theme().ScenePath, Level2Theme().RootName),
        (Level3Theme().ScenePath, Level3Theme().RootName)
    };

    /// <summary>Builds a level into its scene, then reopens the scene that was open before.</summary>
    public static void BuildAndReturn(string scenePath)
    {
        string previous = SceneManager.GetActiveScene().path;
        Build(scenePath == Level2Path ? Level2Theme() : Level3Theme());
        if (!string.IsNullOrEmpty(previous) && previous != scenePath && File.Exists(previous))
        {
            EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
        }
    }

    private static void BuildFromMenu(Theme t)
    {
        if (!EditorUtility.DisplayDialog("Rebuild " + t.SceneName,
                "This replaces everything in " + t.SceneName + " except the Player and cameras. Continue?", "Rebuild", "Cancel"))
        {
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Build(t);
    }

    /// <summary>For batch mode: Unity -batchmode -executeMethod LevelBuilder.BuildFromCommandLine</summary>
    public static void BuildFromCommandLine()
    {
        try
        {
            string folder = Path.Combine(Path.GetTempPath(), "GlimmerLevelPreview");
            foreach (Theme t in new[] { Level1Theme(), Level2Theme(), Level3Theme() })
            {
                Build(t);
                RenderPreviews(folder, t.SceneName.ToLowerInvariant());
            }
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }

    private static void Build(Theme t)
    {
        theme = t;
        EnsureSceneHasPlayer(t.ScenePath);
        Scene scene = EditorSceneManager.OpenScene(t.ScenePath, OpenSceneMode.Single);
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            if (!KeepObjects.Contains(go.name)) Object.DestroyImmediate(go);
        }

        litMaterial = AssetDatabase.LoadAssetAtPath<Material>(UrpMaterials + "Sprite-Lit-Default.mat");
        unlitMaterial = AssetDatabase.LoadAssetAtPath<Material>(UrpMaterials + "Sprite-Unlit-Default.mat");
        rng = new Random(t.Seed); // fixed seed so rebuilding gives the same level
        surfaces.Clear();
        fireflyCount = 0;

        root = new GameObject(t.RootName).transform;
        SetUpPlayerAndCameras();
        BuildLighting();
        BuildBackgrounds();

        ground = Group("Islands", root);
        decor = Group("Decorations", root);
        play = Group("Gameplay", root);
        t.Layout();
        BuildPit();
        BuildAmbientParticles();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log(t.SceneName + " rebuilt.");
    }

    /// <summary>If a level scene has no player yet, start it as a copy of Level 1 (player + cameras).</summary>
    private static void EnsureSceneHasPlayer(string scenePath)
    {
        if (scenePath == Level1Path || File.ReadAllText(scenePath).Contains("m_TagString: Player"))
        {
            return;
        }
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); // make sure it isn't open
        File.Copy(Level1Path, scenePath, true);
        AssetDatabase.ImportAsset(scenePath, ImportAssetOptions.ForceUpdate);
    }

    // ---------- level 1: Moonlit Meadow ----------

    private static Theme Level1Theme() => new Theme
    {
        ScenePath = Level1Path,
        SceneName = "Level1",
        RootName = "Level 1",
        PlayerStart = new Vector3(-6f, 1.5f, 0f),
        EndX = 196f,
        Seed = 1234,
        Background = new Color(0.03f, 0.05f, 0.09f),
        Sky = new Color(0.11f, 0.17f, 0.30f),
        Moonlight = new Color(0.55f, 0.65f, 0.95f),
        MoonlightIntensity = 0.38f,
        MoonOffset = new Vector2(9f, 7f),
        MoonSize = 2.6f,
        Mountains = new Color(0.07f, 0.11f, 0.19f),
        Hills = new Color(0.08f, 0.15f, 0.20f),
        Misty = new Color(0.12f, 0.22f, 0.25f),
        Near = new Color(0.06f, 0.11f, 0.12f),
        Fog = Color.clear,
        MoteA = new Color(1f, 0.85f, 0.5f, 0.8f),
        MoteB = new Color(0.7f, 1f, 0.8f, 0.5f),
        Layout = Level1Layout
    };

    private static void Level1Layout()
    {
        // ---- A: starting meadow, first mural ----
        Island(GrassBig, -6f, 0f, true);
        Island(FlowersBig, 5.5f, 0f, true);
        BigTree(-9f, 0f, 0);
        Mural("L1-M1", 8f, 0f, "tree");
        PollenRow(0f, 4f, 0.9f, 3);

        // ---- B: first jumps, first glowing flower and lantern ----
        PollenArc(new Vector2(11.5f, 1.2f), new Vector2(16f, 2f), 2f, 4);
        Island(GrassSmall, 19f, 1f, true);
        Lantern(21f, 1f);
        Island(GrassMid, 30.5f, 2.5f, true);
        PollenRow(27f, 33f, 3.4f, 3);
        GlowFlower(33f, 2.5f);
        PollenArc(new Vector2(37f, 3.4f), new Vector2(42.5f, 2f), 2.5f, 6); // wide gap: jump + hover
        Island(FlowersMid, 48f, 1f, true);
        Mural("L1-M2", 46f, 1f, "swarm");
        BigTree(51f, 1f, 2);

        // ---- C: rocks, the sleeping plant, firefly 1 on a light platform ----
        Island(RockBig, 60f, 3f, false);
        Lantern(57f, 3f);
        PollenRow(56f, 60f, 3.9f, 3);
        SleepingPlantWall(64.5f, 3f);
        PollenArc(new Vector2(66f, 4f), new Vector2(68.5f, 6f), 1f, 3);
        LightPlatform(69f, 5f, 1.1f, staysLit: true);
        Firefly(69.5f, 7.6f);
        Island(RockMid, 76f, 3f, false);
        Shadow(76.5f, 4.4f, 3f, flying: false);
        Checkpoint(80f, 3f);

        // ---- D: pit crossed on light platforms (pulse to make them solid) ----
        PollenArc(new Vector2(82f, 4f), new Vector2(85f, 4f), 1.5f, 3);
        LightPlatform(85f, 3f, 1.25f, staysLit: false);
        PollenArc(new Vector2(86.5f, 4f), new Vector2(91f, 4.5f), 2f, 4);
        LightPlatform(91f, 3.5f, 1.25f, staysLit: false);
        PollenArc(new Vector2(92.5f, 4.5f), new Vector2(97.5f, 4f), 2f, 4);
        Island(GrassMid, 103f, 3f, true);
        GlowFlower(100f, 3f);
        Lantern(104f, 3f);
        BigTree(107f, 3f, 4);

        // ---- E: floating stones climbing up to firefly 2 ----
        PollenArc(new Vector2(109f, 4f), new Vector2(115.5f, 6f), 2.5f, 5);
        Island(RockSmall, 118.5f, 5f, false);
        Pollen(118.5f, 6f);
        Island(RockSmall, 125.5f, 7f, false);
        Pollen(125.5f, 8f);
        Island(RockSmall, 132.5f, 9f, false);
        Shadow(128f, 11.5f, 3.5f, flying: true);
        Firefly(132.5f, 12f);
        PollenArc(new Vector2(135f, 10f), new Vector2(140.5f, 7f), 1.5f, 4);
        Island(FlowersBig, 146f, 6f, true);
        Checkpoint(142f, 6f);
        Mural("L1-M3", 146.2f, 6f, "shadows");
        GlowFlower(149.5f, 6f);

        // ---- F: long dash gap and a patrolling shadow ----
        PollenRow(153f, 158f, 7.2f, 5);
        Island(RockBig, 165f, 6f, false);
        Lantern(162f, 6f);
        Shadow(165f, 7.4f, 3.5f, flying: false);

        // ---- G: final meadow under a glowing tree, firefly 3 ----
        Island(GrassBig, 177f, 5f, true);
        PollenRow(173f, 181f, 5.9f, 5);
        Island(FlowersSmall, 188f, 5f, true);
        GlowFlower(176f, 5f);
        Lantern(184f, 5f);
        LanternTree(191f, 5f);
        Firefly(189.5f, 7.5f);
    }

    // ---------- level 2: Misty Hollow ----------

    // Down into a dark grotto hung with vines. Its own piece: thorn brambles to jump over.

    private static Theme Level2Theme() => new Theme
    {
        ScenePath = Level2Path,
        SceneName = "Level2",
        RootName = "Level 2 - Misty Hollow",
        PlayerStart = new Vector3(-6f, 1.5f, 0f),
        EndX = 228f,
        Seed = 5678,
        Background = new Color(0.05f, 0.04f, 0.10f),
        Sky = new Color(0.17f, 0.13f, 0.31f),
        Moonlight = new Color(0.66f, 0.58f, 0.95f),
        MoonlightIntensity = 0.34f,
        MoonOffset = new Vector2(-4f, 8f),
        MoonSize = 1.9f,
        Mountains = new Color(0.11f, 0.08f, 0.20f),
        Hills = new Color(0.13f, 0.10f, 0.22f),
        Misty = new Color(0.21f, 0.18f, 0.31f),
        Near = new Color(0.08f, 0.06f, 0.13f),
        Fog = new Color(0.55f, 0.5f, 0.75f, 0.2f),
        MoteA = new Color(0.85f, 0.75f, 1f, 0.7f),
        MoteB = new Color(1f, 0.8f, 0.55f, 0.6f),
        Layout = Level2Layout
    };

    private static void Level2Layout()
    {
        // ---- A: a misty clearing and the first mural ----
        Island(GrassBig, -6f, 0f, true);
        Island(FlowersMid, 5f, 0f, true);
        BigTree(-9.5f, 0f, 3);
        Mural("L2-M1", 5f, 0f, "spark");
        Lantern(9f, 0f);
        PollenRow(-2f, 2f, 0.9f, 3);

        // ---- B: a sleeping plant blocks the path, then a climb to firefly 1 ----
        PollenArc(new Vector2(11f, 1f), new Vector2(16.5f, 2.4f), 2f, 4);
        Island(RockBig, 21f, 1.5f, false);
        SleepingPlantWall(24.5f, 1.5f);
        PollenArc(new Vector2(26.5f, 2.4f), new Vector2(29.5f, 3.9f), 1.5f, 3);
        Island(RockMid, 34f, 3f, false);
        GlowFlower(36.5f, 3f);
        Shadow(33f, 4.4f, 3f, flying: false);
        PollenArc(new Vector2(39f, 3.9f), new Vector2(41.8f, 5.4f), 1.5f, 3);
        Island(GrassSmall, 45f, 4.5f, true);
        Checkpoint(43.5f, 4.5f);
        LightPlatform(50.5f, 6.3f, 1.1f, staysLit: true);
        Firefly(50.5f, 8.6f);

        // ---- C: a long pit crossed on light platforms, with a flying shadow ----
        PollenArc(new Vector2(52f, 7f), new Vector2(56f, 6f), 1.5f, 3);
        LightPlatform(56f, 5f, 1.25f, staysLit: false);
        PollenArc(new Vector2(57.5f, 6f), new Vector2(62.5f, 6.4f), 2f, 4);
        LightPlatform(62.5f, 5.5f, 1.25f, staysLit: false);
        PollenArc(new Vector2(64f, 6.4f), new Vector2(69f, 6.9f), 2f, 4);
        LightPlatform(69f, 6f, 1.25f, staysLit: false);
        Shadow(64f, 9.5f, 4f, flying: true);
        PollenArc(new Vector2(70.5f, 6.9f), new Vector2(75.5f, 6.9f), 2f, 4);
        Island(RockBig, 80f, 6f, false);
        GlowFlower(77.5f, 6f);
        Lantern(82.5f, 6f);
        WarningSign(75.6f, 6f);
        Thorns(80f, 6f); // the hollow's thorns start here

        // ---- D: a second sleeping plant guards the second mural ----
        Island(GrassMid, 95f, 5f, true);
        Checkpoint(90.5f, 5f);
        Mural("L2-M2", 94f, 5f, "waking");
        SleepingPlantWall(99.5f, 5f);
        PollenRow(91.5f, 97f, 5.9f, 4);
        PollenArc(new Vector2(101f, 5.9f), new Vector2(105.5f, 5.9f), 1.8f, 3);
        Island(FlowersBig, 111f, 5f, true);
        Shadow(111f, 6.4f, 3.5f, flying: false);
        Lantern(114.5f, 5f);
        BigTree(108f, 5f, 1);

        // ---- E: stepping stones down into a dark grotto hung with vines, firefly 2 at the bottom ----
        Vine(124.5f, 6f, 4.5f);
        Vine(131.5f, 4f, 5f);
        Vine(135.5f, 2.5f, 6f);
        Vine(141f, 3.5f, 5f);
        Vine(146.5f, 4.5f, 4.5f);
        PollenArc(new Vector2(117f, 5.9f), new Vector2(121f, 3.9f), 1.5f, 3);
        Island(RockSmall, 123f, 3f, false);
        PollenArc(new Vector2(125.5f, 3.9f), new Vector2(128f, 1.9f), 1f, 2);
        Island(RockSmall, 130f, 1f, false);
        Lantern(130.5f, 1f);
        PollenArc(new Vector2(132.5f, 1.9f), new Vector2(135f, -0.1f), 1f, 2);
        Island(RockSmall, 137f, -1f, false);
        Firefly(137f, 1.2f);
        Shadow(134f, 3.5f, 3f, flying: true);
        PollenArc(new Vector2(139.5f, 0f), new Vector2(144.5f, 1.9f), 2f, 4);
        Island(GrassBig, 150f, 1f, true);
        GlowFlower(147f, 1f);
        Thorns(149.8f, 1f);
        Checkpoint(152.5f, 1f);

        // ---- F: climbing back up past shadows ----
        Island(RockMid, 162f, 3f, false);
        PollenRow(158f, 165f, 3.9f, 4);
        PollenArc(new Vector2(167f, 3.9f), new Vector2(169.5f, 5.9f), 1f, 2);
        LightPlatform(171f, 5f, 1.25f, staysLit: false);
        Shadow(172f, 9f, 3.5f, flying: true);
        Island(RockSmall, 178f, 7f, false);
        Pollen(178f, 8f);
        PollenArc(new Vector2(180.5f, 7.9f), new Vector2(185.5f, 7.9f), 1.5f, 3);
        Island(RockBig, 190f, 7f, false);
        Shadow(191f, 8.4f, 3.5f, flying: false);
        Lantern(187f, 7f);

        // ---- G: one last leap into the Lantern Tree's grove ----
        PollenArc(new Vector2(195.5f, 7.9f), new Vector2(201.5f, 7.4f), 2.5f, 5);
        Island(GrassBig, 207f, 6.5f, true);
        Island(FlowersBig, 218f, 6.5f, true);
        GlowFlower(204f, 6.5f);
        Thorns(206.8f, 6.5f);
        Mural("L2-M3", 210.5f, 6.5f, "home");
        LanternTree(221f, 6.5f);
        Firefly(219f, 9f);
    }

    // ---------- level 3: Lantern Heights ----------

    // The last climb, up out of the forest and into the dawn sky to the Great Lantern Tree.
    // Its own pieces: updrafts that carry you up, and cracked stones that crumble under you.
    private static Theme Level3Theme() => new Theme
    {
        ScenePath = Level3Path,
        SceneName = "Level3",
        RootName = "Level 3 - Lantern Heights",
        PlayerStart = new Vector3(-6f, 1.5f, 0f),
        EndX = 226f,
        Seed = 9012,
        Background = new Color(0.07f, 0.04f, 0.08f),
        Sky = new Color(0.30f, 0.16f, 0.26f),
        Moonlight = new Color(0.95f, 0.72f, 0.62f),
        MoonlightIntensity = 0.36f,
        MoonOffset = new Vector2(10f, 5f),
        MoonSize = 3.2f,
        Mountains = new Color(0.16f, 0.08f, 0.16f),
        Hills = new Color(0.20f, 0.10f, 0.18f),
        Misty = new Color(0.30f, 0.16f, 0.24f),
        Near = new Color(0.12f, 0.06f, 0.10f),
        Fog = new Color(0.95f, 0.6f, 0.55f, 0.16f),
        MoteA = new Color(1f, 0.8f, 0.45f, 0.85f),
        MoteB = new Color(1f, 0.6f, 0.7f, 0.6f),
        Clouds = true,
        Layout = Level3Layout
    };

    private static void Level3Layout()
    {
        // ---- A: the foot of the hills, the first mural, and the first updraft ----
        Island(GrassBig, -6f, 0f, true);
        Island(FlowersSmall, 5.5f, 0f, true);
        BigTree(-9f, 0f, 2);
        Mural("L3-M1", 3f, 0f, "roots");
        PollenRow(-3f, 0.5f, 0.9f, 3);
        Updraft(14f, -1f, 8f);             // walk off the edge and the air carries you up
        PollenRow(14f, 14f, 2f, 1);
        Pollen(14f, 4f);
        Pollen(14f, 6f);

        // ---- B: a ledge with a shadow, then crumbling stones ----
        Island(RockMid, 22f, 6f, false);
        Lantern(19.5f, 6f);
        Shadow(23.5f, 7.4f, 2.5f, flying: false);
        CrumblingStone(30.5f, 6.5f);
        Pollen(30.5f, 7.4f);
        CrumblingStone(35.5f, 7f);
        Pollen(35.5f, 7.9f);
        CrumblingStone(40.5f, 7.5f);
        Pollen(40.5f, 8.4f);
        Island(GrassSmall, 48f, 7.5f, true);
        Checkpoint(46f, 7.5f);

        // ---- C: a tall updraft over the pit, firefly 1 riding the wind ----
        Updraft(54.5f, 4f, 15f);
        Pollen(54.5f, 9f);
        Pollen(54.5f, 11f);
        Firefly(54.5f, 13.5f);
        Island(RockBig, 62f, 12f, false);
        GlowFlower(59f, 12f);
        Shadow(63.5f, 13.4f, 2.5f, flying: false);

        // ---- D: light platforms stepping down to a flower meadow and the second mural ----
        PollenArc(new Vector2(67.5f, 12.9f), new Vector2(71f, 11.9f), 1.5f, 3);
        LightPlatform(71f, 11f, 1.25f, staysLit: false);
        PollenArc(new Vector2(72.5f, 11.9f), new Vector2(77.5f, 11.4f), 2f, 4);
        LightPlatform(77.5f, 10.5f, 1.25f, staysLit: false);
        Shadow(78f, 13.8f, 4f, flying: true);
        PollenArc(new Vector2(79f, 11.4f), new Vector2(84f, 10.9f), 2f, 4);
        LightPlatform(84f, 10f, 1.25f, staysLit: false);
        Island(FlowersBig, 95f, 9.5f, true);
        Checkpoint(91.5f, 9.5f);
        Mural("L3-M2", 96f, 9.5f, "sharing");
        GlowFlower(99.2f, 9.5f);

        // ---- E: crumbling stairs up to firefly 2 ----
        CrumblingStone(104.5f, 11f);
        CrumblingStone(109.5f, 12.5f);
        Pollen(109.5f, 13.4f);
        CrumblingStone(114.5f, 14f);
        Firefly(114.5f, 16.6f);
        Island(RockMid, 123f, 14f, false);
        Lantern(125.5f, 14f);
        Shadow(122f, 15.4f, 2.5f, flying: false);

        // ---- F: a running leap, then a sleeping plant ----
        PollenRow(129.5f, 134f, 15f, 4);
        Island(RockBig, 140f, 14f, false);
        Checkpoint(137f, 14f);
        SleepingPlantWall(143.5f, 14f);

        // ---- G: drop into the last big updraft and ride it above the treetops ----
        Updraft(149f, 8f, 21f, 2.6f);
        Pollen(149f, 11f);
        Pollen(149f, 14f);
        Pollen(149f, 17f);
        Shadow(159.5f, 22.5f, 3f, flying: true);
        Island(GrassMid, 157f, 19f, true);
        GlowFlower(154f, 19f);
        Lantern(160f, 19f);

        // ---- H: a light platform, then crumbling stones, high in the sky ----
        LightPlatform(166.5f, 19.5f, 1.25f, staysLit: false);
        Pollen(166.5f, 20.4f);
        CrumblingStone(172f, 20f);
        Pollen(172f, 20.9f);
        CrumblingStone(178f, 20.5f);
        Pollen(178f, 21.4f);
        Island(RockBig, 188f, 20f, false);
        Checkpoint(185f, 20f);
        Shadow(189.5f, 21.4f, 2.5f, flying: false);

        // ---- I: one last leap to the Great Lantern Tree at dawn ----
        PollenArc(new Vector2(193.5f, 20.9f), new Vector2(199.5f, 20.4f), 2.5f, 5);
        Island(GrassBig, 205f, 19.5f, true);
        Island(FlowersBig, 216.5f, 19.5f, true);
        GlowFlower(201.5f, 19.5f);
        Mural("L3-M3", 208f, 19.5f, "dawn");
        LanternTree(219.5f, 19.5f);
        Firefly(217.5f, 22f);
    }

    // ---------- player, cameras, light ----------

    private static void SetUpPlayerAndCameras()
    {
        GameObject player = GameObject.Find("Player");
        player.transform.position = theme.PlayerStart;
        player.GetComponent<SpriteRenderer>().sortingOrder = 10;

        Camera cam = GameObject.Find("Main Camera").GetComponent<Camera>();
        cam.transform.position = new Vector3(theme.PlayerStart.x, theme.PlayerStart.y, -10f);
        cam.orthographicSize = CameraSize;
        cam.backgroundColor = theme.Background;
        cam.clearFlags = CameraClearFlags.SolidColor;

        GameObject vcam = GameObject.Find("CinemachineCamera");
        if (vcam != null)
        {
            vcam.transform.position = new Vector3(theme.PlayerStart.x, theme.PlayerStart.y, -10f);
            foreach (MonoBehaviour mb in vcam.GetComponents<MonoBehaviour>())
            {
                if (mb.GetType().Name != "CinemachineCamera") continue;
                SerializedObject so = new SerializedObject(mb);
                SerializedProperty size = so.FindProperty("Lens.OrthographicSize");
                if (size != null) size.floatValue = CameraSize;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }

    private static void BuildLighting()
    {
        // Dim, cool moonlight over everything. Lit sprites stay dark until the firefly,
        // flowers, and lanterns light them up. LevelRestoration brightens it as you play.
        Light2D moonlight = new GameObject("Moonlight (Global Light 2D)").AddComponent<Light2D>();
        moonlight.transform.SetParent(root);
        moonlight.lightType = Light2D.LightType.Global;
        moonlight.color = theme.Moonlight;
        moonlight.intensity = theme.MoonlightIntensity;
    }

    // ---------- backgrounds ----------

    private static void BuildBackgrounds()
    {
        Transform bg = Group("Background", root);
        Vector3 camStart = new Vector3(theme.PlayerStart.x, theme.PlayerStart.y, -10f);

        // Sky: follows the camera completely.
        Transform sky = Group("Sky", bg);
        Sprite skySprite = SpriteNamed("sky 3", "sky 3");
        Place(sky, skySprite, new Vector2(camStart.x, camStart.y + 2f), 2.2f, -100, true, theme.Sky).name = "Night Sky";
        MakeParallax(sky, 1f, camStart);

        // Moon and stars: almost fixed to the camera.
        Transform stars = Group("Moon and Stars", bg);
        Sprite knob = Knob();
        Vector2 moon = new Vector2(camStart.x, camStart.y) + theme.MoonOffset;
        Place(stars, knob, moon, Sized(knob, theme.MoonSize * 2.1f), -95, true, new Color(0.85f, 0.9f, 1f, 0.035f)).name = "Moon Halo";
        Place(stars, knob, moon, Sized(knob, theme.MoonSize), -94, true, new Color(0.98f, 0.96f, 0.86f, 1f)).name = "Moon";
        for (int i = 0; i < 140; i++)
        {
            float x = camStart.x - 20f + (float)rng.NextDouble() * 70f;
            float y = camStart.y - 2f + (float)rng.NextDouble() * 16f;
            float size = 0.06f + (float)rng.NextDouble() * 0.12f;
            float alpha = 0.25f + (float)rng.NextDouble() * 0.6f;
            Place(stars, knob, new Vector2(x, y), Sized(knob, size), -96, true, new Color(1f, 0.97f, 0.88f, alpha)).name = "Star";
        }
        MakeParallax(stars, 0.95f, camStart);

        if (theme.Clouds)
        {
            // Two bands of slow clouds, one high and one level with the climb.
            Sprite[] clouds = SpritesFrom("clouds");
            Color cloud = new Color(1f, 0.78f, 0.75f, 0.35f);
            ScatterLayer(Group("High Clouds", bg), 0.9f, camStart, clouds, 9f, 6.5f, 1.2f, 2f, -93, cloud, 0.7f);
            ScatterLayer(Group("Low Clouds", bg), 0.75f, camStart, clouds, 12f, 1.5f, 1.4f, 2.4f, -85, cloud * new Color(1f, 1f, 1f, 0.8f), 0.7f);
        }

        // Far mountains, rolling fields, and misty back trees at different depths.
        Sprite mountain = SpriteNamed("mount big", "mount big");
        ScatterLayer(Group("Mountains", bg), 0.85f, camStart, new[] { mountain }, 26f, -4f, 1.1f, 1.4f, -90, theme.Mountains, 0f);

        Sprite[] fields = SpritesFrom("fields. 1");
        ScatterLayer(Group("Hills", bg), 0.7f, camStart, fields, 14f, -6.5f, 2.2f, 2.8f, -80, theme.Hills, 0.4f);

        Sprite[] backTrees = SpritesFrom("back trees");
        ScatterLayer(Group("Misty Trees", bg), 0.5f, camStart, backTrees, 7f, -5.5f, 0.75f, 1.05f, -70, theme.Misty, 0.6f);

        if (theme.Fog.a > 0f)
        {
            // A drifting band of mist between the far and near trees.
            ScatterLayer(Group("Mist", bg), 0.4f, camStart, fields, 12f, -5f, 2.6f, 3.2f, -65, theme.Fog, 0.3f);
        }

        Sprite[] bigTrees = SpritesFrom("new trees").Where(s => s.rect.width > 900).ToArray();
        ScatterLayer(Group("Near Trees", bg), 0.25f, camStart, bigTrees, 11f, -7f, 0.65f, 0.9f, -60, theme.Near, 0.5f);
    }

    /// <summary>Fills a parallax layer with sprites from the start of the level to the end.</summary>
    private static void ScatterLayer(Transform layer, float factor, Vector3 camStart, Sprite[] sprites, float spacing,
        float y, float minScale, float maxScale, int order, Color color, float jitter)
    {
        // A layer with parallax factor f only scrolls (1 - f) of the camera's travel.
        float travel = (theme.EndX - camStart.x) * (1f - factor);
        float from = camStart.x - 30f;
        float to = camStart.x + travel + 30f;
        int i = 0;
        for (float x = from; x <= to; x += spacing * (1f + jitter * ((float)rng.NextDouble() - 0.5f)))
        {
            Sprite sprite = sprites[i++ % sprites.Length];
            float scale = Mathf.Lerp(minScale, maxScale, (float)rng.NextDouble());
            SpriteRenderer r = Place(layer, sprite, Vector2.zero, scale, order, true, color);
            // Sit the bottom of the sprite on the layer's ground line.
            r.transform.position = new Vector3(x, y - sprite.bounds.min.y * scale + camStart.y, 0f);
            r.flipX = rng.NextDouble() > 0.5;
        }
        MakeParallax(layer, factor, camStart);
    }

    // ---------- islands ----------

    // Island sprites: grass (plain), grass (with flowers), rock (stone).
    private static Sprite GrassBig => SpriteNamed("forest gr sides", "forest gr sides_0");
    private static Sprite GrassMid => SpriteNamed("forest gr sides", "forest gr sides_1");
    private static Sprite GrassSmall => SpriteNamed("forest gr sides", "forest gr sides_2");
    private static Sprite FlowersBig => SpriteNamed("forest gr sides", "forest gr sides_9");
    private static Sprite FlowersMid => SpriteNamed("forest gr sides", "forest gr sides_10");
    private static Sprite FlowersSmall => SpriteNamed("forest gr sides", "forest gr sides_11");
    private static Sprite RockBig => SpriteNamed("forest gr sides", "forest gr sides_4");
    private static Sprite RockMid => SpriteNamed("forest gr sides", "forest gr sides_7");
    private static Sprite RockSmall => SpriteNamed("forest gr sides", "forest gr sides_5");

    /// <summary>
    /// Places a floating island so the top of its walkable surface is at topY,
    /// with a box collider that matches the grass/rock top.
    /// </summary>
    private static void Island(Sprite sprite, float x, float topY, bool grassy, float scale = 2f)
    {
        SpriteRenderer r = Place(ground, sprite, Vector2.zero, scale, 0, false, Color.white);
        r.name = sprite.name.Replace("forest gr sides", grassy ? "Grass Island" : "Rock Island");
        Bounds b = sprite.bounds;
        float surface = b.max.y - b.size.y * (grassy ? 0.2f : 0.16f); // local y of the walkable top
        float thickness = b.size.y * 0.5f;
        BoxCollider2D box = r.gameObject.AddComponent<BoxCollider2D>();
        box.size = new Vector2(b.size.x * 0.9f, thickness);
        box.offset = new Vector2(b.center.x, surface - thickness * 0.5f);
        r.transform.position = new Vector3(x, topY - surface * scale, 0f);
        surfaces.Add(new Vector2(x, topY));

        DecorateIsland(x, topY, b.size.x * scale * 0.8f, grassy);
    }

    private static void DecorateIsland(float x, float topY, float width, bool grassy)
    {
        Sprite[] flowers = SpritesFrom("Flowers");
        Sprite[] grass = SpritesFrom("grass");
        Sprite[] bushes = SpritesFrom("first layer greens").Where(s => s.rect.width > 150).ToArray();
        Sprite[] shrubs = SpritesFrom("shrubs.").Where(s => s.rect.width > 200 && s.rect.width < 600).ToArray();

        int count = Mathf.RoundToInt(width / 2.2f);
        for (int i = 0; i < count; i++)
        {
            float px = x - width * 0.5f + width * (float)rng.NextDouble();
            double pick = rng.NextDouble();
            if (grassy && pick < 0.35)
            {
                Ground(decor, flowers[rng.Next(flowers.Length)], px, topY - 0.1f, 1.1f + 0.4f * (float)rng.NextDouble(), 3);
            }
            else if (pick < 0.6)
            {
                Ground(decor, grass[rng.Next(grass.Length)], px, topY - 0.15f, 0.9f + 0.4f * (float)rng.NextDouble(), 4);
            }
            else if (pick < 0.85)
            {
                // Bushes sit behind the player and dip a little into the ground.
                Ground(decor, bushes[rng.Next(bushes.Length)], px, topY - 0.25f, 1.1f + 0.5f * (float)rng.NextDouble(), -2);
            }
            else if (shrubs.Length > 0)
            {
                Ground(decor, shrubs[rng.Next(shrubs.Length)], px, topY - 0.25f, 0.9f + 0.4f * (float)rng.NextDouble(), -3);
            }
        }
    }

    /// <summary>A decoration standing on the ground at (x, groundY).</summary>
    private static SpriteRenderer Ground(Transform parent, Sprite sprite, float x, float groundY, float scale, int order)
    {
        SpriteRenderer r = Place(parent, sprite, Vector2.zero, scale, order, false, Color.white);
        r.transform.position = new Vector3(x, groundY - sprite.bounds.min.y * scale, 0f);
        r.flipX = rng.NextDouble() > 0.5;
        return r;
    }

    private static Sprite[] BigTrees() => SpritesFrom("new trees").Where(s => s.rect.width > 900).OrderBy(s => s.name).ToArray();

    private static void BigTree(float x, float groundY, int index)
    {
        Sprite[] trees = BigTrees();
        Ground(decor, trees[index % trees.Length], x, groundY - 0.4f, 0.75f, -5).name = "Tree";
    }

    private static void LanternTree(float x, float groundY)
    {
        Sprite[] trees = BigTrees();
        SpriteRenderer tree = Ground(decor, trees[1 % trees.Length], x, groundY - 0.4f, 0.95f, -5);
        tree.name = "Lantern Tree";
        AddLight(tree.transform, new Vector3(0f, 6f, 0f), new Color(1f, 0.78f, 0.42f), 1.6f, 9f);
    }

    // ---------- gameplay pieces ----------

    private static void Firefly(float x, float y)
    {
        fireflyCount++;
        GameObject player = GameObject.Find("Player");
        SpriteRenderer playerSprite = player.GetComponent<SpriteRenderer>();
        Light2D playerLight = player.GetComponent<Light2D>();

        GameObject go = new GameObject("Firefly " + fireflyCount);
        go.transform.SetParent(play);
        go.transform.position = new Vector3(x, y, 0f);
        go.transform.localScale = player.transform.localScale * 0.45f;

        SpriteRenderer r = go.AddComponent<SpriteRenderer>();
        r.sprite = playerSprite.sprite;
        r.color = playerSprite.color;
        r.sharedMaterial = playerSprite.sharedMaterial;
        r.sortingOrder = 9;

        go.AddComponent<CircleCollider2D>().radius = 0.9f;
        Color glow = playerLight != null ? playerLight.color : new Color(1f, 0.83f, 0.38f);
        AddLight(go.transform, Vector3.zero, glow, 3f, 2.2f, undoParentScale: true);

        FireflyCollectible firefly = go.AddComponent<FireflyCollectible>();
        SerializedObject so = new SerializedObject(firefly);
        so.FindProperty("fireflyId").stringValue = theme.SceneName + "-Firefly-" + fireflyCount;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void GlowFlower(float x, float groundY)
    {
        Sprite flower = SpriteNamed("Flowers", "Flowers_3");
        SpriteRenderer r = Place(play, flower, Vector2.zero, 2f, 5, false, Color.white);
        r.name = "Glowing Flower";
        r.transform.position = new Vector3(x, groundY - flower.bounds.min.y * 2f - 0.1f, 0f);
        r.gameObject.AddComponent<CircleCollider2D>().radius = 0.6f;
        AddLight(r.transform, Vector3.zero, new Color(1f, 0.8f, 0.45f), 1.4f, 2.5f, undoParentScale: true);
        r.gameObject.AddComponent<GlowFlower>();
    }

    private static void LightPlatform(float x, float topY, float scale, bool staysLit)
    {
        Sprite stone = SpriteNamed("forest gr sides", "forest gr sides_5");
        SpriteRenderer r = Place(play, stone, Vector2.zero, scale, 1, true, new Color(1f, 0.88f, 0.55f));
        r.name = staysLit ? "Light Platform (stays lit)" : "Light Platform";
        Bounds b = stone.bounds;
        float surface = b.max.y - b.size.y * 0.16f;
        BoxCollider2D box = r.gameObject.AddComponent<BoxCollider2D>();
        box.size = new Vector2(b.size.x * 0.9f, b.size.y * 0.5f);
        box.offset = new Vector2(b.center.x, surface - b.size.y * 0.25f);
        r.transform.position = new Vector3(x, topY - surface * scale, 0f);
        AddLight(r.transform, Vector3.zero, new Color(1f, 0.85f, 0.5f), 0.6f, 2.2f, undoParentScale: true);
        surfaces.Add(new Vector2(x, topY));

        LightPlatform platform = r.gameObject.AddComponent<LightPlatform>();
        SerializedObject so = new SerializedObject(platform);
        so.FindProperty("staysLit").boolValue = staysLit;
        so.FindProperty("solidDuration").floatValue = 5f;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SleepingPlantWall(float x, float groundY)
    {
        Sprite plant = SpriteNamed("shrubs.", "shrubs._1");
        SpriteRenderer r = Place(play, plant, Vector2.zero, 1.15f, 2, false, Color.white);
        r.name = "Sleeping Plant";
        r.transform.position = new Vector3(x, groundY - plant.bounds.min.y * 1.15f - 0.2f, 0f);
        BoxCollider2D wall = r.gameObject.AddComponent<BoxCollider2D>();
        wall.size = new Vector2(plant.bounds.size.x * 0.6f, plant.bounds.size.y);
        wall.offset = plant.bounds.center;

        SleepingPlant sleeping = r.gameObject.AddComponent<SleepingPlant>();
        SerializedObject so = new SerializedObject(sleeping);
        so.FindProperty("blockingCollider").objectReferenceValue = wall;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Shadow(float x, float y, float patrol, bool flying)
    {
        Sprite knob = Knob();
        SpriteRenderer body = Place(play, knob, new Vector2(x, y), Sized(knob, 1.3f), 8, true, new Color(0.07f, 0.03f, 0.11f, 0.95f));
        body.name = flying ? "Shadow Creature (flying)" : "Shadow Creature";
        body.gameObject.AddComponent<CircleCollider2D>().radius = knob.bounds.extents.x * 0.85f;

        // Two glowing eyes so it reads as a creature in the dark.
        for (int i = -1; i <= 1; i += 2)
        {
            // Child of the body, so positions and sizes are fractions of the body.
            SpriteRenderer eye = Place(body.transform, knob, Vector2.zero, 1f, 9, true, new Color(1f, 0.35f, 0.45f));
            eye.name = "Eye";
            Vector3 bodySize = knob.bounds.size;
            eye.transform.localPosition = new Vector3(0.18f * i * bodySize.x, 0.1f * bodySize.y, 0f);
            eye.transform.localScale = new Vector3(0.14f, 0.18f, 1f);
        }
        AddLight(body.transform, Vector3.zero, new Color(0.55f, 0.3f, 0.85f), 0.7f, 2f, undoParentScale: true);

        ShadowCreature shadow = body.gameObject.AddComponent<ShadowCreature>();
        SerializedObject so = new SerializedObject(shadow);
        so.FindProperty("patrolDistance").floatValue = patrol;
        so.FindProperty("flying").boolValue = flying;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Checkpoint(float x, float groundY)
    {
        Sprite knob = Knob();
        Sprite box = BoxSprite();

        // Root = the lantern orb (Checkpoint recolors the first sprite it finds).
        float orbScale = Sized(knob, 0.6f);
        SpriteRenderer orb = Place(play, knob, new Vector2(x, groundY + 2.2f), orbScale, 6, false, Color.gray);
        orb.name = "Checkpoint Lantern";

        // Post is a separate object under the same parent (not scaled by the orb).
        Bar(play, box, new Vector2(x, groundY + 1.05f), new Vector2(0.14f, 2.2f), 5, new Color(0.32f, 0.24f, 0.17f)).name = "Checkpoint Post";

        // Trigger sized in world units (divide by the orb's scale).
        BoxCollider2D trigger = orb.gameObject.AddComponent<BoxCollider2D>();
        trigger.size = new Vector2(3f, 5f) / orbScale;
        trigger.offset = new Vector2(0f, -1.5f) / orbScale;
        AddLight(orb.transform, Vector3.zero, new Color(1f, 0.8f, 0.4f), 1.2f, 4f, undoParentScale: true);
        orb.gameObject.AddComponent<Checkpoint>();
    }

    /// <summary>A small hanging lantern on a bent post. Touch or pulse it to light it.</summary>
    private static void Lantern(float x, float groundY)
    {
        Sprite knob = Knob();
        Sprite box = BoxSprite();
        Color wood = new Color(0.3f, 0.22f, 0.15f);

        GameObject go = new GameObject("Lantern");
        go.transform.SetParent(play);
        go.transform.position = new Vector3(x, groundY, 0f);

        Bar(go.transform, box, new Vector2(x, groundY + 0.85f), new Vector2(0.12f, 1.9f), 5, wood).name = "Post";
        Bar(go.transform, box, new Vector2(x + 0.3f, groundY + 1.75f), new Vector2(0.72f, 0.1f), 5, wood).name = "Arm";
        Bar(go.transform, box, new Vector2(x + 0.6f, groundY + 1.58f), new Vector2(0.03f, 0.35f), 5, wood).name = "Hook";
        SpriteRenderer orb = Place(go.transform, knob, new Vector2(x + 0.6f, groundY + 1.25f), Sized(knob, 0.46f), 6, false, Color.gray);
        orb.name = "Lantern Orb";
        Light2D glow = AddLight(orb.transform, Vector3.zero, new Color(1f, 0.8f, 0.45f), 1.6f, 3.6f, undoParentScale: true);

        BoxCollider2D trigger = go.AddComponent<BoxCollider2D>();
        trigger.size = new Vector2(1.8f, 2.6f);
        trigger.offset = new Vector2(0.3f, 1.3f);

        Lantern lantern = go.AddComponent<Lantern>();
        SerializedObject so = new SerializedObject(lantern);
        so.FindProperty("orb").objectReferenceValue = orb;
        so.FindProperty("glow").objectReferenceValue = glow;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Pollen(float x, float y)
    {
        Sprite knob = Knob();
        SpriteRenderer r = Place(play, knob, new Vector2(x, y), Sized(knob, 0.28f), 7, true, new Color(1f, 0.9f, 0.45f, 1f));
        r.name = "Pollen";
        SpriteRenderer halo = Place(r.transform, knob, new Vector2(x, y), 2.6f, 6, true, new Color(1f, 0.85f, 0.4f, 0.22f));
        halo.name = "Halo";
        r.gameObject.AddComponent<CircleCollider2D>().radius = knob.bounds.extents.x * 1.8f;
        r.gameObject.AddComponent<PollenPickup>();
    }

    /// <summary>Pollen along a jump arc from a to b (height = how far the middle rises).</summary>
    private static void PollenArc(Vector2 a, Vector2 b, float height, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float t = count == 1 ? 0.5f : (float)i / (count - 1);
            Vector2 p = Vector2.Lerp(a, b, t) + Vector2.up * (4f * height * t * (1f - t));
            Pollen(p.x, p.y);
        }
    }

    private static void PollenRow(float fromX, float toX, float y, int count) =>
        PollenArc(new Vector2(fromX, y), new Vector2(toX, y), 0f, count);

    // ---------- Level 2 pieces: thorns and vines ----------

    /// <summary>A thorn bramble lying on the ground (hurts and bounces you; jump over it).</summary>
    private static void Thorns(float x, float groundY)
    {
        Sprite bramble = SpriteNamed("danger", "danger_4");
        const float scale = 0.5f;
        SpriteRenderer r = Place(play, bramble, Vector2.zero, scale, 6, false, new Color(0.85f, 0.75f, 0.85f));
        r.name = "Thorns";
        r.transform.position = new Vector3(x, groundY - bramble.bounds.min.y * scale - 0.25f, 0f);
        BoxCollider2D trigger = r.gameObject.AddComponent<BoxCollider2D>();
        trigger.size = new Vector2(bramble.bounds.size.x * 0.8f, bramble.bounds.size.y * 0.55f);
        trigger.offset = new Vector2(bramble.bounds.center.x, bramble.bounds.min.y + bramble.bounds.size.y * 0.4f);
        // A faint red glow so the thorns can be seen coming in the dark.
        AddLight(r.transform, Vector3.zero, new Color(0.9f, 0.3f, 0.35f), 0.45f, 1.8f, undoParentScale: true);
        r.gameObject.AddComponent<Thorns>();
    }

    /// <summary>The skull sign from the sprite pack, warning about thorns ahead.</summary>
    private static void WarningSign(float x, float groundY)
    {
        Sprite sign = SpriteNamed("danger", "danger_3");
        SpriteRenderer r = Place(decor, sign, Vector2.zero, 0.55f, -2, false, Color.white);
        r.name = "Warning Sign";
        r.transform.position = new Vector3(x, groundY - sign.bounds.min.y * 0.55f - 0.15f, 0f);
    }

    /// <summary>A vine hanging down from above the screen into the hollow.</summary>
    private static void Vine(float x, float bottomY, float length)
    {
        Sprite[] vines = SpritesFrom("liana");
        if (vines.Length == 0) return;
        Sprite vine = vines[0];
        float scale = length / vine.bounds.size.x; // the vine is drawn sideways; turn it to hang down
        SpriteRenderer r = Place(decor, vine, new Vector2(x, bottomY + length * 0.5f), scale, -4, false, new Color(0.8f, 0.85f, 0.95f));
        r.name = "Hanging Vine";
        r.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
        r.transform.localScale = new Vector3(scale, scale * 0.45f, 1f);
    }

    // ---------- Level 3 pieces: updrafts and crumbling stones ----------

    /// <summary>A column of rising air from bottomY to topY that lifts the firefly.</summary>
    private static void Updraft(float x, float bottomY, float topY, float width = 2.2f)
    {
        float height = topY - bottomY;
        GameObject go = new GameObject("Updraft");
        go.transform.SetParent(play);
        go.transform.position = new Vector3(x, bottomY + height * 0.5f, 0f);
        BoxCollider2D trigger = go.AddComponent<BoxCollider2D>();
        trigger.size = new Vector2(width, height);
        go.AddComponent<Updraft>();

        // Warm streaks rising through the column so you can see where the air goes up.
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.startLifetime = height / 4f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.6f, 0.7f), new Color(1f, 0.7f, 0.75f, 0.5f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 300;
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = height * 4f;
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(width * 0.8f, 0.1f, 0.1f);
        shape.position = new Vector3(0f, -height * 0.5f, 0f);
        ParticleSystem.VelocityOverLifetimeModule velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
        velocity.y = new ParticleSystem.MinMaxCurve(4f, 4f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        ParticleSystem.ColorOverLifetimeModule fade = ps.colorOverLifetime;
        fade.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
        fade.color = g;
        ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
        psr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(UrpMaterials + "ParticlesUnlit.mat");
        psr.renderMode = ParticleSystemRenderMode.Stretch;
        psr.velocityScale = 0.12f;
        psr.sortingOrder = 4;

        AddLight(go.transform, Vector3.zero, new Color(1f, 0.75f, 0.55f), 0.35f, Mathf.Max(2.5f, height * 0.45f));
    }

    /// <summary>A small cracked stone that drops away a moment after you land on it.</summary>
    private static void CrumblingStone(float x, float topY)
    {
        Sprite stone = SpriteNamed("forest gr sides", "forest gr sides_5");
        const float scale = 1.1f;
        SpriteRenderer r = Place(play, stone, Vector2.zero, scale, 1, false, new Color(0.85f, 0.7f, 0.62f));
        r.name = "Crumbling Stone";
        Bounds b = stone.bounds;
        float surface = b.max.y - b.size.y * 0.16f;
        BoxCollider2D box = r.gameObject.AddComponent<BoxCollider2D>();
        box.size = new Vector2(b.size.x * 0.9f, b.size.y * 0.5f);
        box.offset = new Vector2(b.center.x, surface - b.size.y * 0.25f);
        r.transform.position = new Vector3(x, topY - surface * scale, 0f);
        surfaces.Add(new Vector2(x, topY));

        // Dark cracks painted across the top.
        Sprite box2 = BoxSprite();
        for (int i = -1; i <= 1; i += 2)
        {
            SpriteRenderer crack = Bar(r.transform, box2, new Vector2(x + i * 0.45f, topY - 0.35f), new Vector2(0.06f, 0.55f), 2, new Color(0.15f, 0.08f, 0.1f));
            crack.name = "Crack";
            crack.transform.rotation = Quaternion.Euler(0f, 0f, i * 20f);
        }
        r.gameObject.AddComponent<CrumblingStone>();
    }

    // ---------- murals ----------

    /// <summary>
    /// A stone slab with a painting that only appears inside the firefly's glow.
    /// The painting is made from simple shapes and forest sprites in glowing paint.
    /// </summary>
    private static void Mural(string id, float x, float groundY, string motif)
    {
        Sprite box = BoxSprite();
        GameObject go = new GameObject("Mural " + id);
        go.transform.SetParent(play);
        go.transform.position = new Vector3(x, groundY, 0f);

        Vector2 c = new Vector2(x, groundY + 1.55f); // center of the slab
        Bar(go.transform, box, c, new Vector2(4.6f, 3.3f), -1, new Color(0.34f, 0.35f, 0.40f), lit: true).name = "Stone Slab";

        Transform painting = Group("Painting", go.transform);
        switch (motif)
        {
            case "tree": // The Great Lantern Tree, with fireflies around its crown
                Icon(painting, BigTrees()[1], c.x, c.y - 1.35f, 2.5f, Gold);
                Ring(painting, c + new Vector2(0f, 0.45f), 1.15f, 0.55f, 10, 0.15f, Gold);
                break;
            case "swarm": // fireflies carrying light over a field of flowers
                Sprite[] flowers = SpritesFrom("Flowers");
                Color[] paints = { Teal, Rose, Gold, Teal, Rose };
                for (int i = 0; i < 5; i++)
                {
                    Icon(painting, flowers[i % flowers.Length], c.x - 1.6f + i * 0.8f, c.y - 1.35f, 0.75f, paints[i]);
                }
                for (int i = 0; i < 14; i++)
                {
                    float t = i / 13f;
                    Dot(painting, c + new Vector2(-1.8f + 3.6f * t, 0.45f + 0.4f * Mathf.Sin(t * Mathf.PI * 2.5f)), 0.13f, Gold);
                }
                break;
            case "shadows": // the tree goes dark, shadows arrive, fireflies scatter
                Icon(painting, BigTrees()[1], c.x, c.y - 1.35f, 2.5f, new Color(0.4f, 0.42f, 0.55f, 1f));
                ShadowBlob(painting, c + new Vector2(-1.25f, 0.35f), 0.85f);
                ShadowBlob(painting, c + new Vector2(1.2f, 0.6f), 0.75f);
                ShadowBlob(painting, c + new Vector2(0.15f, 0.95f), 0.6f);
                Dot(painting, c + new Vector2(-1.85f, -1f), 0.13f, Gold);
                Dot(painting, c + new Vector2(1.85f, -0.85f), 0.13f, Gold);
                Dot(painting, c + new Vector2(1.8f, 1.2f), 0.11f, Gold);
                break;
            case "spark": // one small light that the shadows can't put out
                Ring(painting, c + new Vector2(0f, 0.1f), 1.45f, 0.95f, 7, 0f, Ink, shadows: true);
                Dot(painting, c + new Vector2(0f, 0.1f), 1.1f, new Color(1f, 0.82f, 0.45f, 0.3f));
                Dot(painting, c + new Vector2(0f, 0.1f), 0.42f, Gold, 1);
                break;
            case "waking": // a grey plant and a green plant, the firefly between them
                Sprite plant = SpriteNamed("shrubs.", "shrubs._1");
                Icon(painting, plant, c.x - 1.25f, c.y - 1.35f, 1.5f, new Color(0.5f, 0.5f, 0.55f, 1f));
                Icon(painting, plant, c.x + 1.2f, c.y - 1.35f, 2.1f, Teal);
                for (int i = 0; i < 6; i++)
                {
                    Dot(painting, c + new Vector2(-1.6f + i * 0.45f, 0.95f - i * 0.12f), 0.07f + i * 0.015f, Gold);
                }
                Dot(painting, c + new Vector2(0.15f, 0.3f), 0.32f, Gold, 1);
                break;
            case "home": // the Lantern Tree lit again, the whole swarm around it
                Icon(painting, BigTrees()[1], c.x, c.y - 1.35f, 2.6f, Gold);
                Ring(painting, c + new Vector2(0f, 0.45f), 1.2f, 0.6f, 12, 0.14f, Gold);
                Ring(painting, c + new Vector2(0f, 0.45f), 1.75f, 0.95f, 14, 0.09f, Rose);
                for (int i = 0; i < 4; i++)
                {
                    Dot(painting, c + new Vector2(-1.5f + i, -1.2f), 0.16f, Teal);
                }
                break;
            case "roots": // the dimmed tree, shadows wrapped around its roots, drinking its light
                Icon(painting, BigTrees()[1], c.x, c.y - 1.15f, 2.3f, new Color(0.55f, 0.5f, 0.6f, 1f));
                ShadowBlob(painting, c + new Vector2(-1.35f, -1.05f), 0.62f);
                ShadowBlob(painting, c + new Vector2(0f, -1.15f), 0.7f);
                ShadowBlob(painting, c + new Vector2(1.35f, -1.05f), 0.62f);
                for (int i = 0; i < 5; i++)
                {
                    // Little drops of light being pulled down into the shadows.
                    Dot(painting, c + new Vector2(-0.6f + i * 0.3f, 0.3f - i % 2 * 0.25f - i * 0.12f), 0.08f, Gold);
                }
                break;
            case "sharing": // a line of fireflies, each one passing its light on toward the tree
                Icon(painting, BigTrees()[1], c.x + 1.45f, c.y - 1.35f, 2.2f, Gold);
                for (int i = 0; i < 5; i++)
                {
                    Vector2 firefly = c + new Vector2(-1.85f + i * 0.55f, -0.85f + i * 0.38f);
                    Dot(painting, firefly, 0.16f + i * 0.03f, Gold, 1);
                    if (i == 4) break;
                    Vector2 next = c + new Vector2(-1.85f + (i + 1) * 0.55f, -0.85f + (i + 1) * 0.38f);
                    Dot(painting, Vector2.Lerp(firefly, next, 0.35f), 0.06f, Rose);
                    Dot(painting, Vector2.Lerp(firefly, next, 0.65f), 0.06f, Rose);
                }
                break;
            case "dawn": // the tree blazing in front of the rising sun, the last shadows fading away
                Dot(painting, c + new Vector2(0f, -0.3f), 2.6f, new Color(1f, 0.72f, 0.45f, 0.35f));
                Dot(painting, c + new Vector2(0f, -0.3f), 1.7f, new Color(1f, 0.85f, 0.55f, 0.45f));
                Icon(painting, BigTrees()[1], c.x, c.y - 1.35f, 2.6f, Gold, 1);
                Ring(painting, c + new Vector2(0f, 0.45f), 1.25f, 0.65f, 12, 0.13f, Teal, order: 2);
                Ring(painting, c + new Vector2(0f, 0.3f), 1.95f, 1.2f, 16, 0.08f, Rose, order: 2);
                Dot(painting, c + new Vector2(-1.9f, 1.25f), 0.38f, new Color(0.08f, 0.04f, 0.13f, 0.35f));
                Dot(painting, c + new Vector2(1.95f, -1.25f), 0.32f, new Color(0.08f, 0.04f, 0.13f, 0.25f));
                break;
        }

        Light2D hint = AddLight(go.transform, new Vector3(0f, 1.55f, 0f), new Color(1f, 0.85f, 0.55f), 0.5f, 3f);

        Mural mural = go.AddComponent<Mural>();
        SerializedObject so = new SerializedObject(mural);
        so.FindProperty("muralId").stringValue = id;
        so.FindProperty("painting").objectReferenceValue = painting;
        so.FindProperty("hintLight").objectReferenceValue = hint;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Dot(Transform parent, Vector2 position, float size, Color color, int order = 0)
    {
        Sprite knob = Knob();
        Place(parent, knob, position, Sized(knob, size), order, true, color).name = "Paint Dot";
    }

    private static void Ring(Transform parent, Vector2 center, float rx, float ry, int count, float size, Color color, bool shadows = false, int order = 0)
    {
        for (int i = 0; i < count; i++)
        {
            float a = (i + 0.5f) / count * Mathf.PI * 2f;
            Vector2 p = center + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
            if (shadows) ShadowBlob(parent, p, 0.55f);
            else Dot(parent, p, size, color, order);
        }
    }

    private static void ShadowBlob(Transform parent, Vector2 position, float size)
    {
        Dot(parent, position, size, Ink);
        Dot(parent, position + new Vector2(-size * 0.17f, size * 0.08f), size * 0.12f, Ember, 1);
        Dot(parent, position + new Vector2(size * 0.17f, size * 0.08f), size * 0.12f, Ember, 1);
    }

    /// <summary>A sprite painted on a mural, standing on bottomY and height units tall.</summary>
    private static void Icon(Transform parent, Sprite sprite, float x, float bottomY, float height, Color color, int order = 0)
    {
        float scale = height / sprite.bounds.size.y;
        SpriteRenderer r = Place(parent, sprite, Vector2.zero, scale, order, true, color);
        r.transform.position = new Vector3(x - sprite.bounds.center.x * scale, bottomY - sprite.bounds.min.y * scale, 0f);
    }

    // ---------- level-wide pieces ----------

    private static void BuildPit()
    {
        // Falling off anywhere sends you back to the last checkpoint.
        float lowest = surfaces.Count > 0 ? surfaces.Min(s => s.y) : 0f;
        GameObject pit = new GameObject("Pit Kill Zone");
        pit.transform.SetParent(play);
        pit.transform.position = new Vector3(theme.EndX * 0.5f - 10f, lowest - 9f, 0f);
        pit.AddComponent<BoxCollider2D>().size = new Vector2(theme.EndX + 60f, 2f);
        pit.AddComponent<KillZone>();
    }

    private static void BuildAmbientParticles()
    {
        // Slow motes drifting in the air across the whole level.
        GameObject go = new GameObject("Floating Motes");
        go.transform.SetParent(root);
        float low = surfaces.Count > 0 ? surfaces.Min(s => s.y) : 0f;
        float high = surfaces.Count > 0 ? surfaces.Max(s => s.y) : 0f;
        go.transform.position = new Vector3(theme.EndX * 0.5f - 8f, (low + high) * 0.5f + 6f, 0f);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.3f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
        main.startColor = new ParticleSystem.MinMaxGradient(theme.MoteA, theme.MoteB);
        main.maxParticles = 1400;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        ParticleSystem.EmissionModule emission = ps.emission;
        float height = high - low + 18f;
        emission.rateOverTime = 50f * theme.EndX / 196f * height / 18f;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(theme.EndX + 30f, height, 0.1f);

        ParticleSystem.NoiseModule noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.4f;
        noise.frequency = 0.3f;

        ParticleSystem.ColorOverLifetimeModule fade = ps.colorOverLifetime;
        fade.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
        fade.color = g;

        ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
        psr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(UrpMaterials + "ParticlesUnlit.mat");
        psr.sortingOrder = 15;
    }

    // ---------- helpers ----------

    private static Transform Group(string name, Transform parent)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    private static SpriteRenderer Place(Transform parent, Sprite sprite, Vector2 position, float scale, int order, bool unlit, Color color)
    {
        GameObject go = new GameObject(sprite.name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(position.x, position.y, 0f);
        go.transform.localScale = new Vector3(scale, scale, 1f);
        SpriteRenderer r = go.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.color = color;
        r.sortingOrder = order;
        r.sharedMaterial = unlit ? unlitMaterial : litMaterial;
        return r;
    }

    /// <summary>A plain rectangle (posts, slabs) of an exact world size, centered on position.</summary>
    private static SpriteRenderer Bar(Transform parent, Sprite box, Vector2 position, Vector2 size, int order, Color color, bool lit = true)
    {
        SpriteRenderer r = Place(parent, box, position, 1f, order, !lit, color);
        r.transform.localScale = new Vector3(size.x / box.bounds.size.x, size.y / box.bounds.size.y, 1f);
        return r;
    }

    private static Light2D AddLight(Transform parent, Vector3 localPosition, Color color, float intensity, float radius, bool undoParentScale = false)
    {
        GameObject lightObject = new GameObject("Light");
        lightObject.transform.SetParent(parent, false);
        lightObject.transform.localPosition = localPosition;
        if (undoParentScale)
        {
            Vector3 s = parent.lossyScale;
            lightObject.transform.localScale = new Vector3(1f / s.x, 1f / s.y, 1f);
        }
        Light2D light = lightObject.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.pointLightInnerRadius = radius * 0.15f;
        light.pointLightOuterRadius = radius;
        light.falloffIntensity = 0.6f;
        return light;
    }

    private static void MakeParallax(Transform layer, float factor, Vector3 camStart)
    {
        layer.gameObject.AddComponent<Parallax>().Setup(factor, camStart);
    }

    private static Sprite[] SpritesFrom(string textureName)
    {
        return AssetDatabase.LoadAllAssetsAtPath(SpriteFolder + textureName + ".png").OfType<Sprite>().OrderBy(s => s.name).ToArray();
    }

    private static Sprite SpriteNamed(string textureName, string spriteName)
    {
        Sprite sprite = SpritesFrom(textureName).FirstOrDefault(s => s.name == spriteName);
        if (sprite == null) throw new InvalidOperationException("Sprite not found: " + textureName + "/" + spriteName);
        return sprite;
    }

    /// <summary>Scale that makes the sprite worldSize units wide.</summary>
    private static float Sized(Sprite sprite, float worldSize) => worldSize / sprite.bounds.size.x;

    private static Sprite Knob() => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

    private static Sprite BoxSprite() => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

    // ---------- preview (batch mode) ----------

    /// <summary>Renders snapshots along the level to PNG files, applying parallax as in play mode.</summary>
    private static void RenderPreviews(string folder, string prefix)
    {
        Directory.CreateDirectory(folder);
        Camera main = GameObject.Find("Main Camera").GetComponent<Camera>();
        GameObject camObject = new GameObject("Preview Camera");
        Camera cam = camObject.AddComponent<Camera>();
        cam.CopyFrom(main);
        cam.orthographicSize = CameraSize;
        RenderTexture rt = new RenderTexture(1600, 900, 24);
        cam.targetTexture = rt;
        Parallax[] layers = Object.FindObjectsByType<Parallax>(FindObjectsSortMode.None);

        // (Murals are fully painted in the editor; they only start hidden in play mode.)
        const int shots = 10;
        for (int i = 0; i < shots; i++)
        {
            float x = Mathf.Lerp(theme.PlayerStart.x + 4f, theme.EndX - 6f, i / (shots - 1f));
            Vector2 nearest = surfaces.OrderBy(s => Mathf.Abs(s.x - x)).First();
            Vector3 p = new Vector3(x, nearest.y + 3f, -10f);
            cam.transform.position = p;
            foreach (Parallax layer in layers) layer.Apply(p);
            cam.Render();
            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(folder, prefix + "_" + i + ".png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(camObject);
        Debug.Log("Previews saved to " + folder);
    }
}
