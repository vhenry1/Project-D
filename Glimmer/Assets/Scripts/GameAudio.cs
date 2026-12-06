using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public enum Sfx { Click, Jump, Dash, Pulse, Pollen, Rescue, Lantern, PlantWake, Mural, Hurt, Win, Lose }

// All of Glimmer's sound: short effects and a looping ambient music track.
// Everything is synthesized in code when the game starts, so there are no audio files
// to import or license. It creates itself before the first scene and lives for the
// whole game. Master volume is AudioListener.volume (the Options slider).
public class GameAudio : MonoBehaviour
{
    private const int SampleRate = 44100;
    private const int MusicRate = 22050;
    private const float MusicSeconds = 32f;
    private const float MusicVolume = 0.32f;
    private const float EffectsVolume = 0.75f;

    private static GameAudio instance;

    private readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
    private AudioSource[] voices;
    private int nextVoice;
    private AudioSource music;
    private Task<float[]> musicTask;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create()
    {
        if (instance != null) return;
        GameObject go = new GameObject("Game Audio");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<GameAudio>();
    }

    private void Awake()
    {
        voices = new AudioSource[10];
        for (int i = 0; i < voices.Length; i++)
        {
            voices[i] = gameObject.AddComponent<AudioSource>();
            voices[i].playOnAwake = false;
        }
        music = gameObject.AddComponent<AudioSource>();
        music.loop = true;
        music.playOnAwake = false;
        music.volume = MusicVolume;

        BuildEffects();
        musicTask = Task.Run(() => SynthMusic()); // the music takes a moment, so build it off the main thread

        // World events from any level.
        Lantern.Lit += _ => Play(Sfx.Lantern);
        SleepingPlant.Woke += _ => Play(Sfx.PlantWake);
        PollenPickup.Collected += _ => Play(Sfx.Pollen, 0.6f, UnityEngine.Random.Range(0.94f, 1.12f));
        FireflyCollectible.Collected += _ => Play(Sfx.Rescue);
        MuralLibrary.Found += _ => Play(Sfx.Mural);
    }

    private void Update()
    {
        if (musicTask != null && musicTask.IsCompleted)
        {
            if (musicTask.Status == TaskStatus.RanToCompletion)
            {
                float[] samples = musicTask.Result;
                AudioClip clip = AudioClip.Create("Glimmer Ambience", samples.Length, 1, MusicRate, false);
                clip.SetData(samples, 0);
                music.clip = clip;
                music.Play();
            }
            musicTask = null;
        }
    }

    // ---------- Public API ----------

    public static void Play(Sfx sfx, float volume = 1f, float pitch = 1f)
    {
        if (instance == null || !instance.clips.TryGetValue(sfx, out AudioClip clip)) return;
        AudioSource voice = instance.voices[instance.nextVoice];
        instance.nextVoice = (instance.nextVoice + 1) % instance.voices.Length;
        voice.pitch = pitch;
        voice.PlayOneShot(clip, volume * EffectsVolume);
    }

    /// <summary>Menu button click (added to every button by the UI helpers).</summary>
    public static void Click() => Play(Sfx.Click, 0.5f);

    /// <summary>Connects the player's actions in a level to sounds. Called by LevelManager.</summary>
    public static void HookLevel(PlayerController player, GlowMeter glow, LightPulse pulse, LevelManager manager)
    {
        player.Jumped += () => Play(Sfx.Jump, 0.55f, UnityEngine.Random.Range(0.96f, 1.05f));
        player.Dashed += () => Play(Sfx.Dash, 0.7f);
        pulse.Pulsed += _ => Play(Sfx.Pulse);
        glow.Damaged += () => Play(Sfx.Hurt, 0.8f);
        manager.StateChanged += state =>
        {
            if (state == RunState.Won) Play(Sfx.Win);
            else if (state == RunState.Lost) Play(Sfx.Lose);
        };
    }

    // ---------- Sound design ----------

    private void BuildEffects()
    {
        clips[Sfx.Click] = Make("Click", 0.05f, t => Sin(1800f, t) * Decay(t, 90f));
        clips[Sfx.Jump] = Make("Jump", 0.16f, t => Sin(Sweep(380f, 780f, 0.16f, t)) * Attack(t, 0.005f) * Decay(t, 18f));
        clips[Sfx.Dash] = MakeNoise("Dash", 0.22f);
        clips[Sfx.Pulse] = Make("Pulse", 1.1f, t =>
            (Sin(523.25f, t) + 0.7f * Sin(784f, t) + 0.45f * Sin(1046.5f, t) + 0.25f * Sin(1568f, t) * Decay(t, 9f))
            * Attack(t, 0.01f) * Decay(t, 3.2f));
        clips[Sfx.Pollen] = Make("Pollen", 0.12f, t => Sin(Sweep(1320f, 1760f, 0.12f, t)) * Attack(t, 0.002f) * Decay(t, 35f));
        clips[Sfx.Rescue] = Make("Rescue", 1.0f, t => Arpeggio(t, 0.09f, 2.8f, 659.25f, 783.99f, 987.77f, 1318.5f));
        clips[Sfx.Lantern] = Make("Lantern", 1.6f, t =>
            (Sin(392f, t) + 0.6f * Sin(587.33f, t) + 0.4f * Sin(784f, t) + 0.2f * Sin(1174.7f, t) * Decay(t, 6f))
            * Attack(t, 0.02f) * Decay(t, 2.2f));
        clips[Sfx.PlantWake] = Make("Plant Wake", 0.8f, t =>
        {
            float vibrato = 1f + 0.015f * Mathf.Sin(2f * Mathf.PI * 7f * t);
            float body = Triangle(Sweep(220f, 440f, 0.8f, t) * vibrato);
            float sparkle = 0.3f * Sin(Sweep(880f, 1760f, 0.8f, t));
            return (body + sparkle) * Window(t, 0.8f);
        });
        clips[Sfx.Mural] = Make("Mural", 2.2f, t =>
            (Sin(440f, t) + 0.8f * Sin(554.37f, t) + 0.7f * Sin(659.25f, t) + 0.4f * Sin(880f, t))
            * Attack(t, 0.15f) * Decay(t, 1.6f));
        clips[Sfx.Hurt] = Make("Hurt", 0.28f, t =>
        {
            float phase = Sweep(220f, 80f, 0.28f, t);
            return (0.6f * Sin(phase) + 0.4f * Mathf.Sign(Sin(phase))) * Attack(t, 0.004f) * Decay(t, 12f);
        });
        clips[Sfx.Win] = Make("Win", 1.6f, t => Arpeggio(t, 0.12f, 2.2f, 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f));
        clips[Sfx.Lose] = Make("Lose", 1.6f, t => Arpeggio(t, 0.26f, 2.0f, 392f, 329.63f, 261.63f));
    }

    // ---------- Synth helpers ----------

    /// <summary>Renders a function of time into a clip, normalized so it never clips.</summary>
    private static AudioClip Make(string name, float seconds, Func<float, float> wave)
    {
        int count = Mathf.CeilToInt(seconds * SampleRate);
        float[] samples = new float[count];
        for (int i = 0; i < count; i++) samples[i] = wave(i / (float)SampleRate);
        return ToClip(name, samples, 0.8f);
    }

    /// <summary>A soft "whoosh": filtered noise that brightens and fades.</summary>
    private static AudioClip MakeNoise(string name, float seconds)
    {
        int count = Mathf.CeilToInt(seconds * SampleRate);
        float[] samples = new float[count];
        System.Random random = new System.Random(7);
        float filtered = 0f;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)SampleRate;
            float cutoff = Mathf.Lerp(0.04f, 0.25f, t / seconds);
            filtered += cutoff * ((float)random.NextDouble() * 2f - 1f - filtered);
            samples[i] = filtered * Window(t, seconds);
        }
        return ToClip(name, samples, 0.6f);
    }

    private static AudioClip ToClip(string name, float[] samples, float peak)
    {
        float max = 0.0001f;
        foreach (float s in samples) max = Mathf.Max(max, Mathf.Abs(s));
        for (int i = 0; i < samples.Length; i++) samples[i] *= peak / max;
        AudioClip clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static float Sin(float frequency, float t) => Mathf.Sin(2f * Mathf.PI * frequency * t);
    private static float Sin(float phaseCycles) => Mathf.Sin(2f * Mathf.PI * phaseCycles);
    private static float Triangle(float phaseCycles) => 1f - 4f * Mathf.Abs(Mathf.Repeat(phaseCycles + 0.25f, 1f) - 0.5f);

    /// <summary>Phase (in cycles) of a tone gliding from f0 to f1 over the duration.</summary>
    private static float Sweep(float f0, float f1, float duration, float t) => f0 * t + (f1 - f0) * t * t / (2f * duration);

    private static float Attack(float t, float seconds) => Mathf.Clamp01(t / seconds);
    private static float Decay(float t, float rate) => Mathf.Exp(-t * rate);
    private static float Window(float t, float duration) => Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / duration));

    /// <summary>Bell-like notes played one after another.</summary>
    private static float Arpeggio(float t, float spacing, float decay, params float[] notes)
    {
        float sum = 0f;
        for (int n = 0; n < notes.Length; n++)
        {
            float local = t - n * spacing;
            if (local < 0f) break;
            sum += (Sin(notes[n], local) + 0.35f * Sin(notes[n] * 2f, local) * Decay(local, 6f))
                   * Attack(local, 0.004f) * Decay(local, decay);
        }
        return sum;
    }

    /// <summary>
    /// A slow, dreamy 32-second loop: four soft pad chords that crossfade into each other,
    /// a low drone, and a few random high "fireflies" twinkling on top. Everything wraps
    /// around the end of the loop so it repeats without a seam.
    /// </summary>
    private static float[] SynthMusic()
    {
        int length = Mathf.RoundToInt(MusicSeconds * MusicRate);
        float[] samples = new float[length];
        float[][] chords =
        {
            new[] { 220f, 261.63f, 329.63f, 440f },     // A minor
            new[] { 174.61f, 220f, 261.63f, 329.63f },  // F major 7
            new[] { 196f, 261.63f, 329.63f, 392f },     // C over G
            new[] { 196f, 246.94f, 293.66f, 392f }      // G major
        };
        float chordSeconds = MusicSeconds / chords.Length;

        for (int i = 0; i < length; i++)
        {
            float t = i / (float)MusicRate;
            float value = 0f;
            for (int c = 0; c < chords.Length; c++)
            {
                // Each chord fades in and out over two slots; neighbours overlap so the
                // total loudness stays even (sin² + cos² = 1).
                float local = Mathf.Repeat(t - c * chordSeconds + chordSeconds * 0.5f, MusicSeconds);
                if (local >= chordSeconds * 2f) continue;
                float fade = Mathf.Sin(Mathf.PI * local / (chordSeconds * 2f));
                fade *= fade;
                foreach (float note in chords[c])
                {
                    // Two slightly detuned sines make a soft, chorused pad.
                    value += fade * 0.5f * (Sin(note, t) + Sin(note * 1.003f, t));
                }
                value += fade * 0.8f * Sin(chords[c][0] * 0.5f, t); // drone an octave down
            }
            samples[i] = value;
        }

        // Twinkles: A minor pentatonic bells at random (but fixed) times.
        float[] scale = { 880f, 987.77f, 1046.5f, 1318.5f, 1568f, 1760f };
        System.Random random = new System.Random(2026);
        int bellLength = Mathf.RoundToInt(2.5f * MusicRate);
        for (int b = 0; b < 22; b++)
        {
            int start = random.Next(length);
            float note = scale[random.Next(scale.Length)];
            float loudness = 1.5f + (float)random.NextDouble() * 1.5f;
            for (int j = 0; j < bellLength; j++)
            {
                float local = j / (float)MusicRate;
                int index = (start + j) % length;
                samples[index] += loudness * Sin(note, local) * Attack(local, 0.01f) * Decay(local, 2.2f);
            }
        }

        float max = 0.0001f;
        foreach (float s in samples) max = Mathf.Max(max, Mathf.Abs(s));
        for (int i = 0; i < length; i++) samples[i] *= 0.85f / max;
        return samples;
    }
}
