using UnityEngine;

public class VillageArea : MonoBehaviour {
    public static VillageArea Instance { get; private set; }

    public Vector2 HalfExtents = new Vector2(22f, 22f);
    public float SpawnInset = 3f;

    public Vector3 Center => transform.position;

    private void Awake() {
        Instance = this;
    }

    private void OnDestroy() {
        if (Instance == this) Instance = null;
    }

    public Vector3 RandomPoint() {
        return Center + new Vector3(
            Random.Range(-HalfExtents.x + SpawnInset, HalfExtents.x - SpawnInset),
            0f,
            Random.Range(-HalfExtents.y + SpawnInset, HalfExtents.y - SpawnInset));
    }

    private static int BlockMask => ~LayerMask.GetMask("Player", "Villager", "Ignore Raycast", "UI", "TransparentFX");

    public bool IsOpenGround(Vector3 point, float clearance = 0.5f) {
        if (Mathf.Abs(point.y - Center.y) > 0.35f) return false;
        int mask = BlockMask;
        if (Physics.Raycast(point + Vector3.up * 30f, Vector3.down, out RaycastHit top, 40f, mask, QueryTriggerInteraction.Ignore) &&
            top.point.y > point.y + 0.4f) return false;
        bool backfaces = Physics.queriesHitBackfaces;
        Physics.queriesHitBackfaces = true;
        bool roofed = Physics.Raycast(point + Vector3.up * 0.3f, Vector3.up, 20f, mask, QueryTriggerInteraction.Ignore);
        Physics.queriesHitBackfaces = backfaces;
        if (roofed) return false;
        if (Physics.CheckCapsule(point + Vector3.up * (0.25f + clearance), point + Vector3.up * 1.7f, clearance, mask, QueryTriggerInteraction.Ignore)) return false;
        Vector3 anchor = VillageGenerator.Instance != null ? VillageGenerator.Instance.PlayerSpawn : Center;
        if (!UnityEngine.AI.NavMesh.SamplePosition(anchor, out UnityEngine.AI.NavMeshHit a, 4f, UnityEngine.AI.NavMesh.AllAreas)) return true;
        var path = new UnityEngine.AI.NavMeshPath();
        return UnityEngine.AI.NavMesh.CalculatePath(a.position, point, UnityEngine.AI.NavMesh.AllAreas, path) &&
               path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
    }

    public bool TryFindOpenGround(out Vector3 result, Vector3 avoid, float minDistance, int attempts = 40, float clearance = 0.5f) {
        Vector3 fallback = Vector3.zero;
        bool hasFallback = false;
        for (int i = 0; i < attempts; i++) {
            if (!UnityEngine.AI.NavMesh.SamplePosition(RandomPoint(), out UnityEngine.AI.NavMeshHit hit, 2f, UnityEngine.AI.NavMesh.AllAreas)) continue;
            if (!IsOpenGround(hit.position, clearance)) continue;
            Vector3 flat = hit.position - avoid;
            flat.y = 0f;
            if (flat.magnitude < minDistance) {
                if (!hasFallback) {
                    fallback = hit.position;
                    hasFallback = true;
                }
                continue;
            }
            result = hit.position;
            return true;
        }
        result = fallback;
        return hasFallback;
    }

    private void OnDrawGizmosSelected() {
        Gizmos.color = new Color(0.4f, 1f, 0.3f, 0.8f);
        Gizmos.DrawWireCube(transform.position, new Vector3(HalfExtents.x * 2f, 0.1f, HalfExtents.y * 2f));
    }
}
