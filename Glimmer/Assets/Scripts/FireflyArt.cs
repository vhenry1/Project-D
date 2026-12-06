using UnityEngine;

// The firefly's look, drawn in code: a dark body with an orange head, antennae, a
// bright glowing tail, and see-through wings in two flap poses. It replaces the old
// placeholder circle on the player; lost fireflies copy the player's look, so they
// get it too.
public static class FireflyArt
{
    private const int Size = 64;
    private static Sprite[] frames;
    private static float framesPixelsPerUnit;

    /// <summary>Swaps the player's sprite for the firefly and adds the wing flap.
    /// Keeps about the same on-screen size as the sprite it replaces.</summary>
    public static void Apply(GameObject player)
    {
        SpriteRenderer renderer = player.GetComponent<SpriteRenderer>();
        if (renderer == null) return;

        float oldWidth = renderer.sprite != null ? renderer.sprite.bounds.size.x : 0.5f;
        // The body fills about 70% of the image width; the wings and glow use the rest.
        float pixelsPerUnit = Size * 0.7f / Mathf.Max(0.05f, oldWidth);
        renderer.sprite = Frames(pixelsPerUnit)[0];
        renderer.color = Color.white;

        FireflyAnimator animator = player.GetComponent<FireflyAnimator>();
        if (animator == null) animator = player.AddComponent<FireflyAnimator>();
        animator.Frames = Frames(pixelsPerUnit);
    }

    public static Sprite[] Frames(float pixelsPerUnit)
    {
        if (frames != null && Mathf.Approximately(framesPixelsPerUnit, pixelsPerUnit)) return frames;
        framesPixelsPerUnit = pixelsPerUnit;
        frames = new[] { Draw(true, pixelsPerUnit), Draw(false, pixelsPerUnit) };
        return frames;
    }

    // ---------- Drawing ----------

    private static Sprite Draw(bool wingsUp, float pixelsPerUnit)
    {
        Color[] pixels = new Color[Size * Size];

        // Soft halo around the glowing tail.
        Ellipse(pixels, 21f, 29f, 20f, 16f, 0f, new Color(1f, 0.85f, 0.4f, 0.22f));
        // Back wing (behind the body).
        if (wingsUp) Ellipse(pixels, 30f, 41f, 13f, 5f, 55f, new Color(0.82f, 0.9f, 1f, 0.4f));
        else Ellipse(pixels, 28f, 35f, 14f, 4.5f, -5f, new Color(0.82f, 0.9f, 1f, 0.4f));

        // Glowing tail with a hot center.
        Ellipse(pixels, 22f, 28f, 13f, 10f, -8f, new Color(1f, 0.86f, 0.42f, 1f));
        Ellipse(pixels, 20f, 28f, 8f, 6f, -8f, new Color(1f, 0.98f, 0.8f, 1f));

        // Body, head shield, and face.
        Ellipse(pixels, 37f, 31f, 9f, 8f, 0f, new Color(0.24f, 0.17f, 0.13f, 1f));
        Ellipse(pixels, 46f, 32f, 6f, 6.5f, 0f, new Color(0.88f, 0.4f, 0.26f, 1f));
        Ellipse(pixels, 51f, 31f, 4f, 4f, 0f, new Color(0.16f, 0.11f, 0.09f, 1f));
        Ellipse(pixels, 52.5f, 32.5f, 1.4f, 1.4f, 0f, new Color(1f, 1f, 0.95f, 1f)); // eye shine

        // Antennae and little legs.
        Color dark = new Color(0.16f, 0.11f, 0.09f, 1f);
        Line(pixels, 52f, 34f, 59f, 44f, 1.1f, dark);
        Line(pixels, 50f, 35f, 54f, 46f, 1.1f, dark);
        Line(pixels, 34f, 24f, 31f, 18f, 1f, dark);
        Line(pixels, 39f, 24f, 39f, 17f, 1f, dark);
        Line(pixels, 44f, 26f, 47f, 19f, 1f, dark);

        // Front wing (over the body).
        if (wingsUp) Ellipse(pixels, 34f, 43f, 14f, 5.5f, 35f, new Color(0.88f, 0.94f, 1f, 0.55f));
        else Ellipse(pixels, 31f, 37f, 15f, 5f, -12f, new Color(0.88f, 0.94f, 1f, 0.55f));

        Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
        {
            name = wingsUp ? "Firefly Wings Up" : "Firefly Wings Down",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.45f), pixelsPerUnit);
    }

    /// <summary>Paints a rotated, anti-aliased ellipse over the image.</summary>
    private static void Ellipse(Color[] pixels, float cx, float cy, float rx, float ry, float degrees, Color color)
    {
        float radians = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(radians);
        float sin = Mathf.Sin(radians);
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                float dx = x + 0.5f - cx;
                float dy = y + 0.5f - cy;
                float u = (dx * cos + dy * sin) / rx;
                float v = (-dx * sin + dy * cos) / ry;
                float distance = Mathf.Sqrt(u * u + v * v);
                // About one pixel of soft edge.
                float coverage = Mathf.Clamp01((1f - distance) * Mathf.Min(rx, ry) + 0.5f);
                if (coverage > 0f) Blend(pixels, x, y, color, coverage);
            }
        }
    }

    private static void Line(Color[] pixels, float x0, float y0, float x1, float y1, float thickness, Color color)
    {
        Vector2 a = new Vector2(x0, y0);
        Vector2 b = new Vector2(x1, y1);
        Vector2 ab = b - a;
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                float distance = Vector2.Distance(p, a + ab * t);
                float coverage = Mathf.Clamp01(thickness * 0.5f - distance + 0.5f);
                if (coverage > 0f) Blend(pixels, x, y, color, coverage);
            }
        }
    }

    /// <summary>Standard "over" blending.</summary>
    private static void Blend(Color[] pixels, int x, int y, Color color, float coverage)
    {
        int index = y * Size + x;
        Color under = pixels[index];
        float alpha = color.a * coverage;
        float outAlpha = alpha + under.a * (1f - alpha);
        if (outAlpha <= 0f) return;
        Color result = (color * alpha + under * under.a * (1f - alpha)) / outAlpha;
        result.a = outAlpha;
        pixels[index] = result;
    }
}

/// <summary>Flaps the firefly's wings and turns it to face where it's going.</summary>
public class FireflyAnimator : MonoBehaviour
{
    public Sprite[] Frames;
    [SerializeField] private float flapsPerSecond = 9f;

    private SpriteRenderer spriteRenderer;
    private PlayerController player;
    private float offset;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        player = GetComponent<PlayerController>();
        offset = Random.value; // so a group of fireflies doesn't flap in sync
    }

    private void Update()
    {
        if (Frames == null || Frames.Length == 0 || spriteRenderer == null) return;
        // Flap faster while hovering.
        float speed = player != null && player.IsHovering ? flapsPerSecond * 1.8f : flapsPerSecond;
        int frame = Mathf.FloorToInt((Time.time + offset) * speed * Frames.Length) % Frames.Length;
        spriteRenderer.sprite = Frames[frame];
        if (player != null) spriteRenderer.flipX = player.Facing < 0f;
    }
}
