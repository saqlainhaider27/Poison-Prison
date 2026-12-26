using UnityEngine;

public class InfectionBarsGUI : MonoBehaviour {
    private const float BAR_WIDTH = 46f;
    private const float BAR_HEIGHT = 7f;
    private static readonly Vector3 HEAD_OFFSET = new Vector3(0f, 2.3f, 0f);

    private static readonly Color ResistanceColor = new Color(0.95f, 0.45f, 0.25f);

    private GUIStyle _alertStyle;

    private void OnGUI() {
        if (Event.current.type != EventType.Repaint) {
            return;
        }
        Camera cam = Camera.main;
        if (cam == null) {
            return;
        }
        if (!GameManager.InWave || PauseMenu.IsPaused) {
            return;
        }

        foreach (Uninfected v in Uninfected.AllHealthy) {
            if (v.InfectionProgress > 0.01f) {
                DrawBar(cam, v.transform.position + HEAD_OFFSET, v.InfectionProgress,
                    Color.Lerp(new Color(1f, 0.9f, 0.2f), new Color(0.5f, 1f, 0.1f), v.InfectionProgress));
            }
            else if (v.IsImmune) {
                DrawDot(cam, v.transform.position + HEAD_OFFSET, new Color(0.4f, 0.8f, 1f, 0.9f));
            }
        }

        if (_alertStyle == null) {
            _alertStyle = new GUIStyle(GUI.skin.label) {
                fontSize = 26,
                font = UIFactory.TitleFont,
                fontStyle = UIFactory.HasTitleFont ? FontStyle.Normal : FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
            };
            _alertStyle.normal.textColor = new Color(1f, 0.25f, 0.2f);
        }
        foreach (Infected inf in Infected.AllInfected) {
            Vector3 sp = cam.WorldToScreenPoint(inf.transform.position + HEAD_OFFSET);
            if (sp.z <= 0f) continue;
            if (!inf.IsPatientZero && inf.Resistance < inf.MaxResistance) {
                DrawBar(cam, inf.transform.position + HEAD_OFFSET, inf.Resistance / inf.MaxResistance, ResistanceColor);
            }
            if (inf.IsPatientZero) {
                GUI.Label(new Rect(sp.x - 40, Screen.height - sp.y - 48, 80, 30), "ZERO", _alertStyle);
            }
            if (inf.IsStunned) {
                GUI.Label(new Rect(sp.x - 30, Screen.height - sp.y - 20, 60, 30), "zz", _alertStyle);
            }
            else if (inf.IsChasingPlayer) {
                GUI.Label(new Rect(sp.x - 15, Screen.height - sp.y - 20, 30, 30), "!", _alertStyle);
            }
        }
    }

    private static void DrawBar(Camera cam, Vector3 world, float value, Color color) {
        Vector3 sp = cam.WorldToScreenPoint(world);
        if (sp.z <= 0f) return;
        float x = sp.x - BAR_WIDTH * 0.5f;
        float y = Screen.height - sp.y;
        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.7f);
        GUI.DrawTexture(new Rect(x - 1, y - 1, BAR_WIDTH + 2, BAR_HEIGHT + 2), Texture2D.whiteTexture);
        GUI.color = color;
        GUI.DrawTexture(new Rect(x, y, BAR_WIDTH * Mathf.Clamp01(value), BAR_HEIGHT), Texture2D.whiteTexture);
        GUI.color = old;
    }

    private static void DrawDot(Camera cam, Vector3 world, Color color) {
        Vector3 sp = cam.WorldToScreenPoint(world);
        if (sp.z <= 0f) return;
        Color old = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(new Rect(sp.x - 4, Screen.height - sp.y - 4, 8, 8), Texture2D.whiteTexture);
        GUI.color = old;
    }
}
