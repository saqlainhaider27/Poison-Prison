using System.Collections.Generic;
using UnityEngine;

// Keeps track of the passives that build up or react during a wave.
[RequireComponent(typeof(Player))]
public class CharacterPassives : MonoBehaviour {
    private const float LONG_SHOT_PER_METRE = 0.01f;
    private const float RALLY_RADIUS = 8f;
    private const float RALLY_BONUS = 0.02f;
    private const float LONE_RADIUS = 6f;
    private const float LONE_BONUS = 0.3f;
    private const float GUARDIAN_RADIUS = 6f;
    private const float GUARDIAN_SLOWDOWN = 0.75f;
    private const float RUN_DISTANCE = 25f;
    private const float DIG_CHANCE = 0.1f;
    private const int DIG_COINS = 3;
    private const float MOMENTUM_TIME = 3f;
    private const float MOMENTUM_HASTE = 1.15f;
    private const float WIND_TIME = 5f;
    private const float WIND_BONUS = 0.03f;
    private const int WIND_MAX_STACKS = 10;

    private static CharacterPassives _current;

    private readonly Queue<float> _windEnds = new Queue<float>();
    private Vector3 _lastPosition;
    private float _distanceRun;
    private float _momentumUntil;

    private void Awake() {
        _current = this;
        _lastPosition = transform.position;
        GameEvents.OnVillagerCured += HandleCured;
    }

    private void OnDestroy() {
        GameEvents.OnVillagerCured -= HandleCured;
        if (_current == this) _current = null;
    }

    private void Update() {
        while (_windEnds.Count > 0 && Time.time >= _windEnds.Peek()) _windEnds.Dequeue();
        Vector3 step = transform.position - _lastPosition;
        _lastPosition = transform.position;
        step.y = 0f;
        // Bigger jumps are the player being placed on a new map.
        if (GameManager.IsPlaying && step.magnitude < 3f) _distanceRun += step.magnitude;
    }

    private void HandleCured(Vector3 position, bool fromChain, InfectedVariant variant) {
        switch (Characters.Current.Passive) {
            case Passive.GoldDigger:
                if (Random.value < DIG_CHANCE) Pickup.BurstCoins(position, DIG_COINS);
                break;
            case Passive.Momentum:
                _momentumUntil = Time.time + MOMENTUM_TIME;
                break;
            case Passive.WindRunner:
                if (_windEnds.Count >= WIND_MAX_STACKS) _windEnds.Dequeue();
                _windEnds.Enqueue(Time.time + WIND_TIME);
                break;
        }
    }

    public static float Haste => _current != null && Time.time < _current._momentumUntil ? MOMENTUM_HASTE : 1f;
    public static float Speed => _current != null ? 1f + WIND_BONUS * _current._windEnds.Count : 1f;

    public static bool TakeGuaranteedMiracle() {
        if (!Characters.Has(Passive.RunningStart) || _current == null || _current._distanceRun < RUN_DISTANCE) return false;
        _current._distanceRun = 0f;
        return true;
    }

    public static float CureMultiplier(Infected target) {
        if (_current == null) return 1f;
        Vector3 here = _current.transform.position;
        switch (Characters.Current.Passive) {
            case Passive.LongShot:
                return 1f + LONG_SHOT_PER_METRE * Mathf.Sqrt(Cures.FlatSqrDistance(here, target.transform.position));
            case Passive.FirstTouch:
                return target.Resistance >= target.MaxResistance ? 2f : 1f;
            case Passive.LoneHunter:
                foreach (Infected inf in Infected.AllInfected) {
                    if (Cures.FlatSqrDistance(here, inf.transform.position) < LONE_RADIUS * LONE_RADIUS) return 1f;
                }
                return 1f + LONE_BONUS;
            case Passive.Rally:
                int near = 0;
                foreach (Uninfected villager in Uninfected.AllHealthy) {
                    if (Cures.FlatSqrDistance(here, villager.transform.position) < RALLY_RADIUS * RALLY_RADIUS) near++;
                }
                return 1f + RALLY_BONUS * near;
            default:
                return 1f;
        }
    }

    public static float VillagerInfection(Vector3 villager) {
        bool guarded = _current != null && Characters.Has(Passive.Guardian)
            && Cures.FlatSqrDistance(_current.transform.position, villager) < GUARDIAN_RADIUS * GUARDIAN_RADIUS;
        return guarded ? GUARDIAN_SLOWDOWN : 1f;
    }
}
