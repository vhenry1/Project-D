using UnityEngine;

// Particle effects for a level, built in code: a glow trail behind the firefly, and
// bursts for the light pulse, dashing, getting hurt, waking plants, lighting lanterns,
// collecting pollen, and rescuing fireflies. LevelManager adds this automatically.
public class GameEffects : MonoBehaviour
{
    private const int SortingOrder = 40;

    private Material material;
    private ParticleSystem trail;
    private ParticleSystem pulseRing;
    private ParticleSystem sparks;
    private ParticleSystem risingMotes;
    private ParticleSystem shadowBits;
    private float pulseRadius = 4f;

    public void Hook(PlayerController player, GlowMeter glow, LightPulse pulse)
    {
        material = FindParticleMaterial();
        if (material == null)
        {
            Debug.LogWarning("GameEffects: no particle material found, so effects are off.");
            enabled = false;
            return;
        }

        Color glowColor = GameSettings.GlowColor;
        pulseRadius = pulse.Radius;

        trail = BuildTrail(player.transform, glowColor);
        pulseRing = BuildBurst("Pulse Ring", glowColor, 0.35f, 0.45f, new Vector2(0.06f, 0.14f), 0f, 0.15f);
        sparks = BuildBurst("Sparks", Color.white, 0.6f, 1.3f, new Vector2(0.05f, 0.12f), 0.4f, 0.25f);
        risingMotes = BuildBurst("Rising Motes", Color.white, 1.0f, 1.8f, new Vector2(0.06f, 0.13f), -0.15f, 0.7f);
        shadowBits = BuildBurst("Shadow Bits", new Color(0.35f, 0.2f, 0.45f, 1f), 0.35f, 0.6f, new Vector2(0.06f, 0.12f), 0.6f, 0.2f);

        player.Dashed += () => Burst(sparks, player.transform.position, 14, 0.5f, 1.6f, glowColor);
        pulse.Pulsed += origin => PulseRing(origin);
        glow.Damaged += () => Burst(shadowBits, player.transform.position, 14, 1f, 2.5f, new Color(0.35f, 0.2f, 0.45f, 1f));

        SleepingPlant.Woke += OnPlantWoke;
        Lantern.Lit += OnLanternLit;
        PollenPickup.Collected += OnPollen;
        FireflyCollectible.Collected += OnRescue;
    }

    private void OnDestroy()
    {
        SleepingPlant.Woke -= OnPlantWoke;
        Lantern.Lit -= OnLanternLit;
        PollenPickup.Collected -= OnPollen;
        FireflyCollectible.Collected -= OnRescue;
    }

    private void OnPlantWoke(SleepingPlant plant) =>
        Burst(risingMotes, plant.transform.position, 28, 0.4f, 1.4f, new Color(0.7f, 1f, 0.55f, 1f));

    private void OnLanternLit(Lantern lantern) =>
        Burst(sparks, lantern.transform.position, 32, 1f, 3f, new Color(1f, 0.78f, 0.4f, 1f));

    private void OnPollen(PollenPickup pollen) =>
        Burst(sparks, pollen.transform.position, 7, 0.4f, 1.2f, new Color(1f, 0.92f, 0.45f, 1f));

    private void OnRescue(FireflyCollectible firefly) =>
        Burst(sparks, firefly.transform.position, 45, 1f, 4f, GameSettings.GlowColor);

    // ---------- Emitting ----------

    private static void Burst(ParticleSystem system, Vector3 position, int count, float minSpeed, float maxSpeed, Color color)
    {
        if (system == null) return;
        ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams { startColor = color, applyShapeToPosition = true };
        for (int i = 0; i < count; i++)
        {
            Vector2 direction = Random.insideUnitCircle.normalized;
            emit.position = position;
            emit.velocity = direction * Random.Range(minSpeed, maxSpeed);
            system.Emit(emit, 1);
        }
    }

    /// <summary>An even ring of light that travels out to the edge of the pulse.</summary>
    private void PulseRing(Vector2 origin)
    {
        if (pulseRing == null) return;
        const int count = 40;
        float lifetime = 0.45f;
        ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams
        {
            startColor = GameSettings.GlowColor,
            startLifetime = lifetime
        };
        for (int i = 0; i < count; i++)
        {
            float angle = i * Mathf.PI * 2f / count;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            emit.position = origin + direction * 0.3f;
            emit.velocity = direction * (pulseRadius - 0.3f) / lifetime;
            pulseRing.Emit(emit, 1);
        }
    }

    // ---------- Building ----------

    private ParticleSystem BuildTrail(Transform player, Color color)
    {
        ParticleSystem system = NewSystem("Glow Trail", player);
        ParticleSystem.MainModule main = system.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.0f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
        main.startColor = new ParticleSystem.MinMaxGradient(color, Color.Lerp(color, Color.white, 0.5f));
        main.gravityModifier = -0.05f; // drift up a little
        main.maxParticles = 200;

        ParticleSystem.EmissionModule emission = system.emission;
        emission.rateOverTime = 4f;      // a few sparks even when standing still
        emission.rateOverDistance = 7f;  // more as you move

        ParticleSystem.ShapeModule shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.15f;

        Fade(system);
        system.Play();
        return system;
    }

    private ParticleSystem BuildBurst(string name, Color color, float minLife, float maxLife, Vector2 size, float gravity, float shapeRadius)
    {
        ParticleSystem system = NewSystem(name, transform);
        ParticleSystem.MainModule main = system.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(minLife, maxLife);
        main.startSpeed = 0f; // each burst sets its own velocity
        main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
        main.startColor = color;
        main.gravityModifier = gravity;
        main.maxParticles = 400;

        ParticleSystem.EmissionModule emission = system.emission;
        emission.enabled = false; // only Emit() from code

        ParticleSystem.ShapeModule shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = Mathf.Max(0.01f, shapeRadius);

        ParticleSystem.LimitVelocityOverLifetimeModule drag = system.limitVelocityOverLifetime;
        drag.enabled = true;
        drag.limit = 100f;
        drag.drag = 1.5f;

        Fade(system);
        system.Play();
        return system;
    }

    private ParticleSystem NewSystem(string name, Transform parent)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        ParticleSystem system = go.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = system.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.playOnAwake = false;

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.sortingOrder = SortingOrder;
        return system;
    }

    private static void Fade(ParticleSystem system)
    {
        ParticleSystem.ColorOverLifetimeModule colorOverLifetime = system.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0f, 1f) });
        colorOverLifetime.color = gradient;

        ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = system.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
    }

    /// <summary>Reuses the material of the level's floating motes (built by the level builder),
    /// or falls back to URP's unlit particle shader.</summary>
    private static Material FindParticleMaterial()
    {
        foreach (ParticleSystemRenderer existing in FindObjectsByType<ParticleSystemRenderer>(FindObjectsSortMode.None))
        {
            if (existing.sharedMaterial != null) return existing.sharedMaterial;
        }
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        return shader != null ? new Material(shader) : null;
    }
}
