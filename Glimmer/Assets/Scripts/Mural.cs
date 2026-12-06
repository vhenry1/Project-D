using UnityEngine;
using UnityEngine.Rendering.Universal;

// A hidden painting on a stone slab. The painting only shows up inside the firefly's glow:
// stand close and it fades in, walk away and it fades out again (faintly, once found).
// Staying in the light until it's fully shown "finds" the mural and saves it to the gallery.
public class Mural : MonoBehaviour
{
    [SerializeField] private string muralId;
    [Tooltip("Parent of the sprites that make up the painting (the part that fades in).")]
    [SerializeField] private Transform painting;
    [Tooltip("Optional soft light that hints there's something here.")]
    [SerializeField] private Light2D hintLight;
    [SerializeField] private float revealSeconds = 1.2f;
    [Tooltip("How visible a found mural stays when you're not standing near it.")]
    [SerializeField] private float foundAlpha = 0.3f;
    [Tooltip("Extra reach added to the player's light radius.")]
    [SerializeField] private float extraReach = 1f;

    private SpriteRenderer[] parts;
    private Color[] baseColors;
    private Bounds area;
    private Transform player;
    private Light2D playerLight;
    private float reveal;
    private bool found;
    private float hintBase;

    public string MuralId => muralId;
    public bool IsRevealed => reveal >= 0.95f;

    private void Awake()
    {
        Transform root = painting != null ? painting : transform;
        parts = root.GetComponentsInChildren<SpriteRenderer>();
        baseColors = new Color[parts.Length];
        area = new Bounds(transform.position, Vector3.zero);
        for (int i = 0; i < parts.Length; i++)
        {
            baseColors[i] = parts[i].color;
        }
        foreach (SpriteRenderer r in GetComponentsInChildren<SpriteRenderer>())
        {
            area.Encapsulate(r.bounds);
        }

        MuralInfo info = MuralLibrary.Find(muralId);
        found = info != null && info.IsFound;
        reveal = found ? foundAlpha : 0f;
        if (hintLight != null) hintBase = hintLight.intensity;
        ApplyAlpha();
    }

    private void Update()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return;
            player = p.transform;
            playerLight = p.GetComponentInChildren<Light2D>();
        }

        float reach = (playerLight != null ? playerLight.pointLightOuterRadius : 2.5f) + extraReach;
        Vector3 p2 = new Vector3(player.position.x, player.position.y, area.center.z);
        bool inGlow = area.SqrDistance(p2) <= reach * reach;

        float target = inGlow ? 1f : (found ? foundAlpha : 0f);
        reveal = Mathf.MoveTowards(reveal, target, Time.deltaTime / revealSeconds);
        ApplyAlpha();

        if (inGlow && IsRevealed && !found)
        {
            found = true;
            MuralLibrary.MarkFound(muralId);
        }

        // A gentle pulsing hint until the mural is found.
        if (hintLight != null)
        {
            float pulse = 0.6f + 0.4f * Mathf.Sin(Time.time * 2f);
            hintLight.intensity = found ? hintBase * 0.4f : hintBase * pulse * (1f - reveal);
        }
    }

    private void ApplyAlpha()
    {
        for (int i = 0; i < parts.Length; i++)
        {
            Color c = baseColors[i];
            c.a *= reveal;
            parts[i].color = c;
        }
    }
}
