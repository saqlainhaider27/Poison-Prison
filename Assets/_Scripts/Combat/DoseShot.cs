using UnityEngine;

// A small dose of medicine that flies straight and stops at the first infected or wall.
public class DoseShot : MonoBehaviour {
    private const float SPEED = 26f;
    private const float WALL_CHECK_RADIUS = 0.05f;

    private Vector3 _direction;
    private float _contact;
    private float _cure;
    private float _remaining;
    private Color _color;

    public static void Fire(Vector3 from, Infected target, float contact, float cure, float range, Color color) {
        float flight = Vector3.Distance(from, target.transform.position) / SPEED;
        Vector3 to = target.transform.position + target.Velocity * flight + Vector3.up * 1.1f;
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "DoseShot";
        Destroy(go.GetComponent<Collider>());
        go.transform.position = from;
        go.transform.rotation = Quaternion.LookRotation(to - from);
        go.transform.localScale = new Vector3(0.16f, 0.16f, 0.5f);
        VisualUtil.SetColor(go, color, 2.5f);
        DoseShot shot = go.AddComponent<DoseShot>();
        shot._direction = (to - from).normalized;
        shot._contact = contact;
        shot._cure = cure;
        shot._remaining = range + 3f;
        shot._color = color;
    }

    private void Update() {
        float step = SPEED * Time.deltaTime;
        // Short steps so a slow frame cannot carry it through someone.
        while (step > 0f) {
            float d = Mathf.Min(step, 0.4f);
            step -= d;
            if (Physics.SphereCast(transform.position, WALL_CHECK_RADIUS, _direction, out _, d, Villager.SightMask, QueryTriggerInteraction.Ignore)) {
                Burst(null);
                return;
            }
            transform.position += _direction * d;
            _remaining -= d;
            Infected hit = Cures.Nearest(transform.position, _contact);
            if (hit != null || _remaining <= 0f) {
                Burst(hit);
                return;
            }
        }
    }

    private void Burst(Infected hit) {
        if (hit != null) {
            SplashEffect.Spawn(hit.transform.position, _contact + 0.4f, new Color(_color.r, _color.g, _color.b, 0.5f));
            Cures.Hit(hit, _cure);
        }
        Destroy(gameObject);
    }
}
