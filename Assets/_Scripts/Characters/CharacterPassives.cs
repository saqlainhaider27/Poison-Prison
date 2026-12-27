using System.Collections.Generic;
using UnityEngine;

// Keeps track of the passives that build up or react during a wave.
[RequireComponent(typeof(Player))]
public class CharacterPassives : MonoBehaviour {
    private const int WIND_MAX_STACKS = 10;

    private static CharacterPassives _current;

    private readonly Queue<float> _windEnds = new Queue<float>();
    private Vector3 _lastPosition;
    private float _distanceRun;
    private float _momentumUntil;

    // The numbers set on the current character's asset.
    private static float Amount => Characters.Current.PassiveAmount;
    private static float Percent => Amount / 100f;
    private static float Extra => Characters.Current.PassiveExtra;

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
                if (Random.value < Percent) Pickup.BurstCoins(position, Mathf.RoundToInt(Extra));
                break;
            case Passive.Momentum:
                _momentumUntil = Time.time + Extra;
                break;
            case Passive.WindRunner:
                if (_windEnds.Count >= WIND_MAX_STACKS) _windEnds.Dequeue();
                _windEnds.Enqueue(Time.time + Extra);
                break;
        }
    }

    public static float Haste => _current != null && Time.time < _current._momentumUntil ? 1f + Percent : 1f;
    public static float Speed => _current != null && _current._windEnds.Count > 0 ? 1f + Percent * _current._windEnds.Count : 1f;

    public static bool TakeGuaranteedMiracle() {
        if (!Characters.Has(Passive.RunningStart) || _current == null || _current._distanceRun < Amount) return false;
        _current._distanceRun = 0f;
        return true;
    }

    public static float CureMultiplier(Infected target) {
        if (_current == null) return 1f;
        Vector3 here = _current.transform.position;
        switch (Characters.Current.Passive) {
            case Passive.LongShot:
                return 1f + Percent * Mathf.Sqrt(Cures.FlatSqrDistance(here, target.transform.position));
            case Passive.FirstTouch:
                return target.Resistance >= target.MaxResistance ? 1f + Percent : 1f;
            case Passive.LoneHunter:
                foreach (Infected inf in Infected.AllInfected) {
                    if (Cures.FlatSqrDistance(here, inf.transform.position) < Extra * Extra) return 1f;
                }
                return 1f + Percent;
            case Passive.Rally:
                int near = 0;
                foreach (Uninfected villager in Uninfected.AllHealthy) {
                    if (Cures.FlatSqrDistance(here, villager.transform.position) < Extra * Extra) near++;
                }
                return 1f + Percent * near;
            default:
                return 1f;
        }
    }

    public static float VillagerInfection(Vector3 villager) {
        bool guarded = _current != null && Characters.Has(Passive.Guardian)
            && Cures.FlatSqrDistance(_current.transform.position, villager) < Extra * Extra;
        return guarded ? 1f - Percent : 1f;
    }
}
