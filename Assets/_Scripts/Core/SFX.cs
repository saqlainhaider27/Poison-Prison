using UnityEngine;

public static class SFX {
    public static AudioClip Coin, Splash, Cure, Hurt, Buy, Denied, WaveStart, WaveClear, Warning, PowerUp, Combo, Throw;

    private static AudioSource _source;
    private const int RATE = 44100;

    public static void Init(GameObject host) {
        _source = host.GetComponent<AudioSource>();
        if (_source == null) {
            _source = host.AddComponent<AudioSource>();
        }
        _source.playOnAwake = false;
        _source.spatialBlend = 0f;
        _source.ignoreListenerPause = true;

        if (Coin != null) return;
        Coin = Tone("coin", new[] { 988f, 1319f }, 0.12f, 0.35f, Wave.Square, 0.25f);
        Splash = Noise("splash", 0.35f, 0.5f);
        Cure = Tone("cure", new[] { 523f, 659f, 784f }, 0.25f, 0.35f, Wave.Sine, 0f);
        Hurt = Tone("hurt", new[] { 220f, 140f }, 0.35f, 0.5f, Wave.Saw, 0f);
        Buy = Tone("buy", new[] { 784f, 1046f }, 0.15f, 0.35f, Wave.Square, 0.2f);
        Denied = Tone("denied", new[] { 180f, 160f }, 0.2f, 0.35f, Wave.Square, 0f);
        WaveStart = Tone("wavestart", new[] { 392f, 523f, 659f }, 0.45f, 0.35f, Wave.Triangle, 0f);
        WaveClear = Tone("waveclear", new[] { 523f, 659f, 784f, 1046f }, 0.6f, 0.4f, Wave.Triangle, 0f);
        Warning = Tone("warning", new[] { 440f, 330f, 440f, 330f }, 0.5f, 0.3f, Wave.Square, 0f);
        PowerUp = Tone("powerup", new[] { 440f, 554f, 659f, 880f }, 0.3f, 0.35f, Wave.Square, 0.15f);
        Combo = Tone("combo", new[] { 659f, 880f, 1175f }, 0.2f, 0.35f, Wave.Square, 0.2f);
        Throw = Noise("throw", 0.12f, 0.25f);
    }

    public static void Play(AudioClip clip, float volume = 1f, float pitch = 1f) {
        if (clip == null || _source == null) return;
        _source.pitch = pitch;
        _source.PlayOneShot(clip, volume);
    }

    private enum Wave { Sine, Square, Saw, Triangle }

    private static AudioClip Tone(string name, float[] notes, float duration, float volume, Wave wave, float slide) {
        int samples = Mathf.CeilToInt(RATE * duration);
        float[] data = new float[samples];
        int perNote = samples / notes.Length;
        float phase = 0f;
        for (int i = 0; i < samples; i++) {
            int n = Mathf.Min(i / perNote, notes.Length - 1);
            float local = (i - n * perNote) / (float)perNote;
            float freq = notes[n] * (1f + slide * local);
            phase += freq / RATE;
            float p = phase - Mathf.Floor(phase);
            float s;
            switch (wave) {
                case Wave.Square: s = p < 0.5f ? 1f : -1f; break;
                case Wave.Saw: s = p * 2f - 1f; break;
                case Wave.Triangle: s = 1f - 4f * Mathf.Abs(p - 0.5f); break;
                default: s = Mathf.Sin(p * Mathf.PI * 2f); break;
            }
            float env = Mathf.Clamp01(local * 40f) * (1f - local * 0.7f);
            float tail = 1f - Mathf.Pow(i / (float)samples, 3f);
            data[i] = s * env * tail * volume * (wave == Wave.Square ? 0.5f : 1f);
        }
        AudioClip clip = AudioClip.Create(name, samples, 1, RATE, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip Noise(string name, float duration, float volume) {
        int samples = Mathf.CeilToInt(RATE * duration);
        float[] data = new float[samples];
        float last = 0f;
        var rng = new System.Random(name.GetHashCode());
        for (int i = 0; i < samples; i++) {
            float t = i / (float)samples;
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            last = Mathf.Lerp(last, white, 0.25f + 0.5f * (1f - t));
            data[i] = last * Mathf.Pow(1f - t, 2f) * volume;
        }
        AudioClip clip = AudioClip.Create(name, samples, 1, RATE, false);
        clip.SetData(data, 0);
        return clip;
    }
}
