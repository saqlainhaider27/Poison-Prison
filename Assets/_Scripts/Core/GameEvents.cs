using System;
using UnityEngine;

public static class GameEvents {
    public static event Action<Villager> OnVillagerInfected;
    public static event Action<Vector3, bool, InfectedVariant> OnVillagerCured;
    public static event Action<Vector3> OnInfectedWeakened;
    public static event Action<string, Color> OnToast;
    public static event Action<int, Vector3> OnMultiCure;

    public static void RaiseVillagerInfected(Villager v) => OnVillagerInfected?.Invoke(v);
    public static void RaiseVillagerCured(Vector3 pos, bool fromChain, InfectedVariant variant) => OnVillagerCured?.Invoke(pos, fromChain, variant);
    public static void RaiseInfectedWeakened(Vector3 pos) => OnInfectedWeakened?.Invoke(pos);
    public static void RaiseMultiCure(int count, Vector3 pos) => OnMultiCure?.Invoke(count, pos);
    public static void Toast(string message) => OnToast?.Invoke(message, Color.white);
    public static void Toast(string message, Color color) => OnToast?.Invoke(message, color);

    public static void Reset() {
        OnVillagerInfected = null;
        OnVillagerCured = null;
        OnInfectedWeakened = null;
        OnToast = null;
        OnMultiCure = null;
    }
}

public static class VillagePrefabs {
    public static GameObject UninfectedPrefab;
    public static GameObject InfectedPrefab;
}
