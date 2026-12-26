using System;
using System.Collections.Generic;
using UnityEngine;

// Runs every carried weapon and shows the glow of timed powerups on the player.
[RequireComponent(typeof(Player))]
public class PlayerWeapons : MonoBehaviour {
    private readonly List<Weapon> _weapons = new List<Weapon>();
    private Player _player;
    private Loadout _loadout;
    private bool _visible = true;
    private GameObject _speedFx;
    private GameObject _immunityFx;
    private Renderer _hospitalRing;

    private const float BORROWED_TIME = 0.1f;

    public IReadOnlyList<Weapon> Weapons => _weapons;

    private void Awake() {
        _player = GetComponent<Player>();
        _loadout = Loadout.Instance;
        _loadout.OnChanged += Rebuild;
        GameEvents.OnVillagerCured += HandleCured;
        Rebuild();
    }

    private void OnDestroy() {
        _loadout.OnChanged -= Rebuild;
        GameEvents.OnVillagerCured -= HandleCured;
        Clear();
        Weapon.DestroyRing(_hospitalRing);
    }

    private void HandleCured(Vector3 position, bool fromChain, InfectedVariant variant) {
        if (!RunProgress.Instance.Has(Relic.BorrowedTime)) return;
        foreach (Weapon w in _weapons) w.CutCooldown(BORROWED_TIME);
    }

    private void Clear() {
        foreach (Weapon w in _weapons) w.Dispose();
        _weapons.Clear();
    }

    private void Rebuild() {
        Clear();
        var seen = new Dictionary<WeaponDef, int>();
        var copies = new Dictionary<WeaponDef, int>();
        foreach (WeaponItem item in _loadout.Weapons) {
            copies.TryGetValue(item.Def, out int n);
            copies[item.Def] = n + 1;
        }
        for (int i = 0; i < _loadout.Weapons.Count; i++) {
            WeaponItem item = _loadout.Weapons[i];
            WeaponDef def = item.Def;
            seen.TryGetValue(def, out int copy);
            seen[def] = copy + 1;
            Weapon weapon = def.Create();
            weapon.Equip(item, transform, i, _loadout.Weapons.Count, copy, copies[def]);
            weapon.SetVisible(_visible);
            _weapons.Add(weapon);
        }
    }

    private void LateUpdate() {
        GameManager gm = GameManager.Instance;
        bool inField = gm != null && (gm.State == GameState.Playing || gm.State == GameState.Countdown) && !_player.IsDead;
        if (inField != _visible) {
            _visible = inField;
            foreach (Weapon w in _weapons) w.SetVisible(inField);
        }

        bool fighting = GameManager.IsPlaying && !_player.IsDead;
        ToggleFx(ref _speedFx, fighting && PlayerStats.Instance.HasEffect(TimedEffect.SpeedBurst), l => l.SpeedTrail, Vector3.zero);
        ToggleFx(ref _immunityFx, fighting && PlayerStats.Instance.HasEffect(TimedEffect.Immunity), l => l.ImmunityShield, Vector3.up);

        ShowHospital(fighting && _player.HospitalOpen);

        if (!inField) return;
        float dt = Time.deltaTime;
        foreach (Weapon w in _weapons) {
            if (fighting) w.Tick(dt);
            w.Animate(dt);
        }
    }

    private void ShowHospital(bool on) {
        if (_hospitalRing == null) {
            if (!on) return;
            _hospitalRing = Weapon.CreateGroundRing("FieldHospital", new Color(0.9f, 0.95f, 1f, 0.7f), 0.12f, 12f);
        }
        _hospitalRing.gameObject.SetActive(on);
        if (on) Weapon.PlaceRing(_hospitalRing, transform.position, Player.HOSPITAL_RADIUS);
    }

    private void ToggleFx(ref GameObject fx, bool on, Func<GameFX, GameObject> pick, Vector3 offset) {
        if (on && fx == null) {
            fx = GameFX.Attach(pick, transform, offset);
        }
        else if (!on && fx != null) {
            Destroy(fx);
            fx = null;
        }
    }
}
