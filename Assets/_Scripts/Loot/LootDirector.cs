using UnityEngine;
using UnityEngine.AI;

public class LootDirector : MonoBehaviour {
    [SerializeField] private float _crateInterval = 14f;
    [SerializeField] private int _maxCratesOnMap = 2;

    private const float DROPS_PER_LUCK = 0.005f;

    private float _nextCrate;

    private void OnEnable() {
        GameEvents.OnVillagerCured += HandleVillagerCured;
    }
    private void OnDisable() {
        GameEvents.OnVillagerCured -= HandleVillagerCured;
    }

    public void OnWaveStarted() {
        _nextCrate = Time.time + _crateInterval * 0.6f;
    }

    private void Update() {
        if (!GameManager.IsPlaying) {
            return;
        }
        if (Time.time >= _nextCrate) {
            _nextCrate = Time.time + _crateInterval * Random.Range(0.75f, 1.25f);
            if (CountCrates() < _maxCratesOnMap) {
                SpawnCrate();
            }
        }
    }

    private static int CountCrates() {
        int n = 0;
        foreach (Pickup p in Pickup.All) {
            if (p.Kind == PickupKind.Crate) n++;
        }
        return n;
    }

    private void HandleVillagerCured(Vector3 position, bool fromChain, InfectedVariant variant) {
        float chance = (PlayerStats.Instance.Get(StatType.LootChance) + PlayerStats.Instance.Get(StatType.Luck) * DROPS_PER_LUCK) * (fromChain ? 0.5f : 1f);
        if (variant == InfectedVariant.Brute) chance += 0.3f;
        if (Random.value < chance) {
            DropLoot(position);
        }
    }

    private static void DropLoot(Vector3 position) {
        float r = Random.value;
        if (r < 0.55f) Pickup.BurstCoins(position, Random.Range(3, 7));
        else Pickup.Pop(r < 0.93f ? PickupKind.RandomBuff : PickupKind.Heart, position);
    }

    private void SpawnCrate() {
        if (VillageArea.Instance != null) {
            Vector3 avoid = Player.Exists ? Player.Instance.transform.position : Vector3.zero;
            if (VillageArea.Instance.TryFindOpenGround(out Vector3 spot, avoid, 6f, 40, 0.9f)) {
                Pickup.Spawn(PickupKind.Crate, spot);
                SFX.Play(SFX.Crate, 0.8f);
                GameEvents.Toast("A supply crate has dropped!", new Color(1f, 0.85f, 0.3f));
            }
            return;
        }
        for (int attempt = 0; attempt < 12; attempt++) {
            Vector3 candidate = VillageArea.Instance != null
                ? VillageArea.Instance.RandomPoint()
                : new Vector3(Random.Range(-18f, 18f), 0f, Random.Range(-18f, 18f));
            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 3f, NavMesh.AllAreas)) {
                Pickup.Spawn(PickupKind.Crate, hit.position);
                GameEvents.Toast("A supply crate has dropped!", new Color(1f, 0.85f, 0.3f));
                return;
            }
        }
    }
}
