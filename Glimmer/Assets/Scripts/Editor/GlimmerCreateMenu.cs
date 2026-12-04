using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Adds a "GameObject > Glimmer" menu (also in the Hierarchy's right-click menu) that places
// ready-to-use level pieces at the center of the Scene view. Each piece uses placeholder
// sprites so you can swap in the Forest sprite pack art later.
public static class GlimmerCreateMenu
{
    private const string Menu = "GameObject/Glimmer/";

    [MenuItem(Menu + "Glowing Flower", false, 10)]
    private static void CreateFlower(MenuCommand command)
    {
        GameObject go = Create("Glowing Flower", command, Knob(), new Color(1f, 0.85f, 0.45f), new Vector3(0.6f, 0.6f, 1f));
        go.AddComponent<CircleCollider2D>().radius = 0.6f;
        AddLight(go, new Color(1f, 0.8f, 0.45f), 1.2f, 1.5f);
        go.AddComponent<GlowFlower>();
    }

    [MenuItem(Menu + "Light Platform", false, 11)]
    private static void CreateLightPlatform(MenuCommand command)
    {
        GameObject go = Create("Light Platform", command, Box(), new Color(1f, 0.9f, 0.6f), new Vector3(2.5f, 0.35f, 1f));
        go.AddComponent<BoxCollider2D>();
        AddLight(go, new Color(1f, 0.85f, 0.5f), 0.4f, 1.5f);
        go.AddComponent<LightPlatform>();
    }

    [MenuItem(Menu + "Sleeping Plant (wall)", false, 12)]
    private static void CreatePlant(MenuCommand command)
    {
        GameObject go = Create("Sleeping Plant", command, Box(), new Color(0.35f, 0.38f, 0.42f), new Vector3(0.8f, 3f, 1f));
        BoxCollider2D wall = go.AddComponent<BoxCollider2D>();
        SleepingPlant plant = go.AddComponent<SleepingPlant>();
        SerializedObject so = new SerializedObject(plant);
        so.FindProperty("blockingCollider").objectReferenceValue = wall;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    [MenuItem(Menu + "Shadow Creature", false, 13)]
    private static void CreateShadow(MenuCommand command)
    {
        GameObject go = Create("Shadow Creature", command, Knob(), new Color(0.12f, 0.05f, 0.18f), new Vector3(0.9f, 0.9f, 1f));
        go.AddComponent<CircleCollider2D>().radius = 0.45f;
        go.AddComponent<ShadowCreature>();
    }

    [MenuItem(Menu + "Checkpoint Lantern", false, 14)]
    private static void CreateCheckpoint(MenuCommand command)
    {
        GameObject go = Create("Checkpoint", command, Box(), new Color(0.45f, 0.45f, 0.5f), new Vector3(0.4f, 1f, 1f));
        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(2f, 3f);
        AddLight(go, new Color(1f, 0.8f, 0.4f), 1f, 3f);
        go.AddComponent<Checkpoint>();
    }

    [MenuItem(Menu + "Pit Kill Zone", false, 15)]
    private static void CreateKillZone(MenuCommand command)
    {
        GameObject go = new GameObject("Pit Kill Zone");
        Place(go, command);
        go.AddComponent<BoxCollider2D>().size = new Vector2(30f, 2f);
        go.AddComponent<KillZone>();
    }

    [MenuItem(Menu + "End Lantern (Level Goal)", false, 16)]
    private static void CreateGoal(MenuCommand command)
    {
        GameObject go = Create("End Lantern", command, Box(), new Color(1f, 0.82f, 0.4f), new Vector3(0.7f, 1.4f, 1f));
        go.AddComponent<BoxCollider2D>().size = new Vector2(2f, 2f);
        AddLight(go, new Color(1f, 0.8f, 0.4f), 2f, 6f);
        go.AddComponent<LevelGoal>();
    }

    // ---------- helpers ----------

    private static GameObject Create(string name, MenuCommand command, Sprite sprite, Color color, Vector3 scale)
    {
        GameObject go = new GameObject(name);
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        go.transform.localScale = scale;
        Place(go, command);
        return go;
    }

    private static void Place(GameObject go, MenuCommand command)
    {
        GameObjectUtility.SetParentAndAlign(go, command.context as GameObject);
        if (command.context == null && SceneView.lastActiveSceneView != null)
        {
            Vector3 pivot = SceneView.lastActiveSceneView.pivot;
            go.transform.position = new Vector3(pivot.x, pivot.y, 0f);
        }
        Undo.RegisterCreatedObjectUndo(go, "Create " + go.name);
        Selection.activeObject = go;
    }

    private static void AddLight(GameObject parent, Color color, float intensity, float radius)
    {
        GameObject lightObject = new GameObject("Light");
        lightObject.transform.SetParent(parent.transform, false);
        // Undo the parent's scale so the light radius is in world units.
        Vector3 s = parent.transform.localScale;
        lightObject.transform.localScale = new Vector3(1f / s.x, 1f / s.y, 1f);
        Light2D light = lightObject.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.pointLightOuterRadius = radius;
    }

    private static Sprite Knob() => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
    private static Sprite Box() => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
}
