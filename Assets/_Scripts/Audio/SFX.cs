using System.Collections.Generic;
using UnityEngine;

public static class SFX {
    public static AudioClip Coin, Splash, Cure, Hurt, Buy, Denied, WaveStart, Warning, PowerUp, Combo, Throw;
    public static AudioClip Infect, Tick, Crate, Click, Bell, Drink, Ward, Speed, PatientZero;

    private const int VOICES = 12;
    private const float MIN_GAP = 0.045f;

    private static AudioSource[] _voices;
    private static int _next;
    private static readonly Dictionary<AudioClip, float> _lastPlayed = new Dictionary<AudioClip, float>();

    public static float Volume = 1f;

    public static void Init(GameObject host) {
        if (_voices == null || _voices[0] == null) {
            var holder = new GameObject("SFX Voices");
            holder.transform.SetParent(host.transform, false);
            _voices = new AudioSource[VOICES];
            for (int i = 0; i < VOICES; i++) {
                AudioSource s = holder.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                s.ignoreListenerPause = true;
                _voices[i] = s;
            }
        }
        _lastPlayed.Clear();

        if (Coin != null) return;
        Coin = Load("sfx_coin");
        Splash = Load("sfx_splash");
        Cure = Load("sfx_cure");
        Hurt = Load("sfx_hurt");
        Buy = Load("sfx_buy");
        Denied = Load("sfx_denied");
        WaveStart = Load("sfx_wavestart");
        Warning = Load("sfx_warning");
        PowerUp = Load("sfx_powerup");
        Combo = Load("sfx_combo");
        Throw = Load("sfx_throw");
        Infect = Load("sfx_infect");
        Tick = Load("sfx_tick");
        Crate = Load("sfx_crate");
        Click = Load("sfx_click");
        Bell = Load("sfx_bell");
        Drink = Load("sfx_drink");
        Ward = Load("sfx_ward");
        Speed = Load("sfx_speed");
        PatientZero = Load("sfx_zero");
    }

    private static AudioClip Load(string name) => Resources.Load<AudioClip>("Audio/" + name);

    public static void Play(AudioClip clip, float volume = 1f, float pitch = 1f) {
        if (clip == null || _voices == null) return;
        float now = Time.unscaledTime;
        if (_lastPlayed.TryGetValue(clip, out float last) && now - last < MIN_GAP) return;
        _lastPlayed[clip] = now;

        AudioSource voice = null;
        for (int i = 0; i < VOICES; i++) {
            AudioSource s = _voices[(_next + i) % VOICES];
            if (!s.isPlaying) {
                voice = s;
                _next = (_next + i + 1) % VOICES;
                break;
            }
        }
        if (voice == null) {
            voice = _voices[_next];
            _next = (_next + 1) % VOICES;
        }
        voice.Stop();
        voice.clip = clip;
        voice.pitch = pitch * Random.Range(0.96f, 1.04f);
        voice.volume = Mathf.Clamp01(volume * Volume);
        voice.Play();
    }
}
